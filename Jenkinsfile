
pipeline {
    agent any

    options {
        timestamps()
    }

    environment {
        BOOKING_IMAGE = 'shahd1s/4082-booking-service'
        CAPACITY_IMAGE = 'shahd1s/4082-ticket-capacity-service'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm
            }
        }

        stage('Restore') {
            steps {
                bat 'dotnet restore SCM-4082.slnx'
            }
        }

        stage('Build') {
            steps {
                bat 'dotnet build SCM-4082.slnx --no-restore --configuration Release'
            }
        }

        stage('Docker Build') {
           steps {
               bat '''
    powershell -NoProfile -NonInteractive -Command "$env:DOCKERHUB_TOKEN | & 'C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe' login -u $env:DOCKERHUB_USER --password-stdin"
    if errorlevel 1 exit /b 1

    "C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" push %CAPACITY_IMAGE%:%BUILD_NUMBER%
    if errorlevel 1 exit /b 1

    "C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" push %BOOKING_IMAGE%:%BUILD_NUMBER%
    if errorlevel 1 exit /b 1
''' }
        }
        stage('Docker Push') {
            steps {
        withCredentials([usernamePassword(
            credentialsId: 'dockerhub-creds-new',
            usernameVariable: 'DOCKERHUB_USER',
            passwordVariable: 'DOCKERHUB_TOKEN'
        )]) {
            bat '''
                echo %DOCKERHUB_TOKEN% | "C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" login -u %DOCKERHUB_USER% --password-stdin
                "C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" push %CAPACITY_IMAGE%:%BUILD_NUMBER%
                "C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" push %BOOKING_IMAGE%:%BUILD_NUMBER%
            '''
        }
    }
}
    }

    post {
        success {
            echo 'SCM-4082 pipeline completed successfully.'
        }
        failure {
            echo 'SCM-4082 pipeline failed. Check the stage logs.'
        }
    }
}
