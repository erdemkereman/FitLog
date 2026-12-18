pipeline {
    agent {
        label 'dotnet10'
    }

    stages {
        stage('Restore') {
            steps {
                sh 'dotnet restore'
            }
        }

        stage('Build') {
            steps {
                sh 'dotnet build --configuration Release --no-restore'
            }
        }

        stage('Test') {
            steps {
                sh 'dotnet test --configuration Release --no-build --no-restore'
            }
        }
    }

    post {
        success {
            echo 'FitLog CI pipeline completed successfully.'
        }

        failure {
            echo 'FitLog CI pipeline failed.'
        }
    }
}