FROM jenkins/inbound-agent:jdk21 AS agent
FROM docker:29-cli AS docker-cli

FROM mcr.microsoft.com/dotnet/sdk:10.0
USER root
RUN apt-get update && \
    apt-get install -y --no-install-recommends git openjdk-21-jre-headless openssh-client ca-certificates curl python3 && \
    rm -rf /var/lib/apt/lists/*

COPY --from=agent /usr/share/jenkins/agent.jar /usr/share/jenkins/agent.jar
COPY --from=docker-cli /usr/local/bin/docker /usr/local/bin/docker
COPY --from=docker-cli /usr/local/libexec/docker/cli-plugins/ /usr/local/libexec/docker/cli-plugins/
RUN useradd -m -s /bin/bash jenkins
USER jenkins
WORKDIR /home/jenkins
ENTRYPOINT ["java", "-jar", "/usr/share/jenkins/agent.jar"]
