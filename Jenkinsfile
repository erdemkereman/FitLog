pipeline {
    agent { label 'dotnet10' }

    options {
        disableConcurrentBuilds()
        skipDefaultCheckout(true)
        timestamps()
        timeout(time: 45, unit: 'MINUTES')
    }

    parameters {
        booleanParam(name: 'DEPLOY_PRODUCTION', defaultValue: false,
            description: 'Request a manual production deployment after a successful main build.')
    }

    environment {
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        FITLOG_REGISTRY = 'ghcr.io'
        FITLOG_IMAGE_REPO = 'ghcr.io/erdemkereman/fitlog-api'
        FITLOG_MIGRATION_REPO = 'ghcr.io/erdemkereman/fitlog-migrations'
    }

    stages {
        stage('Checkout') {
            steps {
                // Do not reuse artifacts or credentials from older builds.
                deleteDir()
                checkout scm
                script {
                    env.FITLOG_SHA = sh(script: 'git rev-parse HEAD', returnStdout: true).trim()
                    env.FITLOG_TAG = "sha-${env.FITLOG_SHA}-b${env.BUILD_NUMBER}"
                }
            }
        }

        stage('Restore') {
            steps { sh 'dotnet restore FitLog.slnx' }
        }

        stage('Build') {
            steps { sh 'dotnet build FitLog.slnx --configuration Release --no-restore' }
        }

        stage('Test') {
            steps {
                sh 'dotnet test FitLog.slnx --configuration Release --no-build --no-restore --logger trx --results-directory "$WORKSPACE/artifacts/tests"'
                sh 'python3 -m unittest discover -s tests/infra -v'
            }
        }

        stage('Docker Build') {
            when { not { changeRequest() } }
            steps {
                sh '''
                    set -eu
                    docker info >/dev/null
                    docker build --platform linux/amd64 --label "org.opencontainers.image.revision=$FITLOG_SHA" \
                        -t "$FITLOG_IMAGE_REPO:$FITLOG_TAG" .
                '''
            }
        }

      stage('Migration artifact') {
          when { not { changeRequest() } }
            steps {
                sh 'bash scripts/build-migration.sh'
                sh '''
                    docker build --platform linux/amd64 \
                        --label "org.opencontainers.image.revision=$FITLOG_SHA" \
                        -f deploy/Dockerfile.migrations -t "$FITLOG_MIGRATION_REPO:$FITLOG_TAG" artifacts/migration
                '''
            }
        }

        stage('Registry Push') {
            when { branch 'main' }
            steps {
                withCredentials([usernamePassword(credentialsId: 'fitlog-ghcr-publisher',
                    usernameVariable: 'REGISTRY_USER', passwordVariable: 'REGISTRY_TOKEN')]) {
                    sh 'bash scripts/publish-images.sh'
                }
                archiveArtifacts artifacts: 'artifacts/release.env, artifacts/migration/**',
                    fingerprint: true
            }
        }

        stage('Approve production') {
            when {
                beforeInput true
                allOf {
                    branch 'main'
                    expression { params.DEPLOY_PRODUCTION }
                }
            }
            input {
                message 'Deploy this tested image? Confirm a verified database backup, reviewed migration SQL, and compatibility with the previous application version.'
                ok 'Approve deployment'
            }
            steps { echo "Approved deployment of ${env.FITLOG_SHA}" }
        }

        stage('Deploy production') {
            when {
                allOf {
                    branch 'main'
                    expression { params.DEPLOY_PRODUCTION }
                }
            }
            steps {
                withCredentials([
                    sshUserPrivateKey(credentialsId: 'fitlog-production-ssh', keyFileVariable: 'DEPLOY_KEY', usernameVariable: 'DEPLOY_USER'),
                    string(credentialsId: 'fitlog-production-host', variable: 'DEPLOY_HOST'),
                    file(credentialsId: 'fitlog-production-known-hosts', variable: 'DEPLOY_KNOWN_HOSTS')
                ]) {
                    sh 'bash scripts/deploy-remote.sh'
                }
            }
        }
    }

    post {
        always {
            archiveArtifacts artifacts: 'artifacts/tests/**/*.trx', allowEmptyArchive: true
            sh '''
                if [ -n "${FITLOG_TAG:-}" ]; then
                    docker image rm "$FITLOG_IMAGE_REPO:$FITLOG_TAG" "$FITLOG_MIGRATION_REPO:$FITLOG_TAG" >/dev/null 2>&1 || true
                fi
            '''
        }
        success { echo 'FitLog pipeline completed successfully.' }
        failure { echo 'FitLog pipeline failed. Later stages were blocked or deployment failed.' }
    }
}
