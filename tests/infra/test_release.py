"""Offline deployment/publish contract tests. Fake docker/ssh/curl are never real services."""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

PROJECT = Path(__file__).resolve().parents[2]

def manifest(sha: str, api: str, migrator: str) -> str:
    return (
        f"FITLOG_SHA={sha * 40}\n"
        f"FITLOG_IMAGE=ghcr.io/erdemkereman/fitlog-api@sha256:{api * 64}\n"
        f"FITLOG_MIGRATION_IMAGE=ghcr.io/erdemkereman/fitlog-migrations@sha256:{migrator * 64}\n"
    )

OLD = manifest("a", "b", "c")
NEW = manifest("d", "e", "f")

FAKE_DOCKER = r"""#!/usr/bin/env bash
set -eu
printf 'docker %s\n' "$*" >> "$FAKE_LOG"
case "$1" in
    login)
        cat >/dev/null
        exit 0
        ;;
    logout) exit 0 ;;
    push)
        if [[ "$2" == *fitlog-api:* ]]; then digest=$(printf 'a%.0s' {1..64}); else
            if [[ "${FAIL_MIGRATION_PUSH:-0}" == 1 ]]; then exit 1; fi
            digest=$(printf 'b%.0s' {1..64})
        fi
        printf '%s: digest: sha256:%s size: 123\n' "${2##*:}" "$digest"
        ;;
    compose)
        if [[ " $* " == *' run '* ]]; then
            [[ "${FAIL_MIGRATION:-0}" != 1 ]] || exit 1
        elif [[ " $* " == *' up '* && " $* " == *candidate.* && "${FAIL_CANDIDATE:-0}" == 1 ]]; then
            exit 1
        elif [[ " $* " == *' up '* && " $* " == *current.env* && "${FAIL_RESTORE:-0}" == 1 ]]; then
            exit 1
        fi
        ;;
esac
"""
FAKE_CURL = r"""#!/usr/bin/env bash
set -eu
printf 'curl %s\n' "$*" >> "$FAKE_LOG"
if [[ "${FAIL_SMOKE:-0}" == 1 ]]; then exit 1; fi
if [[ "${FAIL_HEALTH_BODY:-0}" == 1 && "$*" == *health/ready* ]]; then printf "not healthy"; exit 0; fi
if [[ " $* " == *'%{http_code}'* ]]; then printf '401'; else printf 'Healthy'; fi
"""

class Scripts(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.deploy = self.root / "deploy"
        shutil.copytree(PROJECT / "deploy", self.deploy)
        self.state = self.deploy / "state"
        self.state.mkdir()
        self.log = self.root / "commands.log"
        self.log.write_text("")
        self.bin = self.root / "bin"
        self.bin.mkdir()
        self.install_fake("docker", FAKE_DOCKER)
        self.install_fake("curl", FAKE_CURL)
        self.install_fake("sleep", "#!/usr/bin/env bash\nexit 0\n")
        (self.deploy / ".env").write_text("FITLOG_DOMAIN=test.example.net\n")
        (self.deploy / "migration.env").write_text("FITLOG_MIGRATION_CONNECTION_STRING=mock-connection\n")
        self.env = os.environ | {
            "PATH": str(self.bin) + os.pathsep + os.environ["PATH"],
            "FAKE_LOG": str(self.log),
            "BRANCH_NAME": "main",
            "FITLOG_REGISTRY": "ghcr.io",
            "FITLOG_SHA": "d" * 40,
            "FITLOG_TAG": "sha-" + "d" * 40 + "-b1",
            "FITLOG_IMAGE_REPO": "ghcr.io/erdemkereman/fitlog-api",
            "FITLOG_MIGRATION_REPO": "ghcr.io/erdemkereman/fitlog-migrations",
            "REGISTRY_USER": "mock-user",
            "REGISTRY_TOKEN": "fake-token-not-real",
        }

    def install_fake(self, name, content):
        path = self.bin / name
        path.write_text(content)
        path.chmod(0o755)

    def run_script(self, script, *args, input=None, **env):
        return subprocess.run(
            ["bash", str(script), *args], input=input, text=True,
            cwd=self.root, env=self.env | env, capture_output=True, timeout=20,
        )

    def deploy_release(self, contents=NEW, **env):
        return self.run_script(self.deploy / "scripts/deploy.sh",
                               "--stdin", "--approved-compatible", input=contents, **env)

    def test_all_scripts_have_valid_bash_syntax(self):
        paths = [*PROJECT.glob("scripts/*.sh"), *PROJECT.glob("deploy/scripts/*.sh")]
        for path in paths:
            with self.subTest(path=path.name):
                result = subprocess.run(["bash", "-n", str(path)], capture_output=True)
                self.assertEqual(0, result.returncode, result.stderr.decode())

    def test_manifest_validation_rejects_extra_lines_and_shell_injection(self):
        for invalid in [NEW + "EXTRA=oops\n", NEW.replace("ghcr.io", "other.io", 1),
                        NEW + NEW, NEW.replace("FITLOG_SHA=", "FITLOG_SHA=$(touch marker)"),
                        NEW.replace("sha256:", "latest:", 1)]:
            with self.subTest(invalid=invalid[:50]):
                self.assertNotEqual(0, self.deploy_release(invalid).returncode)
        self.assertEqual("", self.log.read_text())
        self.assertFalse((self.root / "marker").exists())

    def test_deploy_success_updates_state_after_migration_and_smoke(self):
        (self.state / "current.env").write_text(OLD)
        result = self.deploy_release()
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertEqual(NEW, (self.state / "current.env").read_text())
        self.assertEqual(OLD, (self.state / "previous.env").read_text())
        log = self.log.read_text()
        self.assertLess(log.index(" pull "), log.index(" run "))
        self.assertLess(log.index(" run "), log.index(" up "))
        self.assertIn("https://test.example.net/health/ready", log)
        self.assertIn("https://test.example.net/api/Workout", log)

    def test_migration_failure_never_rolls_out_candidate(self):
        (self.state / "current.env").write_text(OLD)
        result = self.deploy_release(FAIL_MIGRATION="1")
        self.assertNotEqual(0, result.returncode)
        self.assertEqual(OLD, (self.state / "current.env").read_text())
        self.assertNotIn(" up ", self.log.read_text())

    def test_rollout_failure_restores_prior_application_without_migrating_back(self):
        (self.state / "current.env").write_text(OLD)
        result = self.deploy_release(FAIL_CANDIDATE="1")
        self.assertNotEqual(0, result.returncode)
        self.assertEqual(OLD, (self.state / "current.env").read_text())
        log = self.log.read_text()
        self.assertEqual(1, log.count(" run "))
        self.assertIn("current.env", log)
        self.assertIn("Previous application restored", result.stderr)

    def test_invalid_readiness_response_never_records_release(self):
        result = self.deploy_release(FAIL_HEALTH_BODY="1")
        self.assertNotEqual(0, result.returncode)
        self.assertFalse((self.state / "current.env").exists())
        self.assertIn(" stop api", self.log.read_text())

    def test_first_deployment_failure_stops_candidate(self):
        result = self.deploy_release(FAIL_CANDIDATE="1")
        self.assertNotEqual(0, result.returncode)
        self.assertIn(" stop api", self.log.read_text())
        self.assertFalse((self.state / "current.env").exists())

    def test_manual_rollback_requires_approval_and_never_runs_migration(self):
        (self.state / "current.env").write_text(NEW)
        (self.state / "previous.env").write_text(OLD)
        rollback = self.deploy / "scripts/rollback.sh"
        self.assertNotEqual(0, self.run_script(rollback).returncode)
        result = self.run_script(rollback, "--approved-compatible")
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertEqual(OLD, (self.state / "current.env").read_text())
        self.assertEqual(NEW, (self.state / "rollforward.env").read_text())
        self.assertNotIn(" run ", self.log.read_text())

    def test_non_main_cannot_publish_even_when_script_is_called_directly(self):
        result = self.run_script(PROJECT / "scripts/publish-images.sh", BRANCH_NAME="feature/Fit-053")
        self.assertNotEqual(0, result.returncode)
        self.assertEqual("", self.log.read_text())

    def test_publication_records_both_exact_registry_digests_and_hides_token(self):
        result = self.run_script(PROJECT / "scripts/publish-images.sh")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual(manifest("d", "a", "b"), (self.root / "artifacts/release.env").read_text())
        log = self.log.read_text()
        self.assertIn("--password-stdin", log)
        self.assertNotIn("fake-token-not-real", log + result.stdout + result.stderr)
        self.assertIn("docker logout ghcr.io", log)

    def test_second_push_failure_does_not_produce_deployable_manifest(self):
        result = self.run_script(PROJECT / "scripts/publish-images.sh", FAIL_MIGRATION_PUSH="1")
        self.assertNotEqual(0, result.returncode)
        self.assertFalse((self.root / "artifacts/release.env").exists())
        self.assertIn("docker logout ghcr.io", self.log.read_text())

if __name__ == "__main__":
    unittest.main()
