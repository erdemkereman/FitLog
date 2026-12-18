FROM jenkins/inbound-agent:jdk21 AS agent

FROM mcr.microsoft.com/dotnet/sdk:10.0

USER root

RUN apt-get update && \
    apt-get install -y git openjdk-21-jre-headless && \
    rm -rf /var/lib/apt/lists/*

COPY --from=agent /usr/share/jenkins/agent.jar /usr/share/jenkins/agent.jar

RUN useradd -m -s /bin/bash jenkins

USER jenkins

WORKDIR /home/jenkins

ENTRYPOINT ["java", "-jar", "/usr/share/jenkins/agent.jar"]