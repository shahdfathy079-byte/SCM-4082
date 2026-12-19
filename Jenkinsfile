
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
                bat '"C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" version'
                bat '"C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" build -f TicketCapacityService/Dockerfile -t %CAPACITY_IMAGE%:%BUILD_NUMBER% .'
                bat '"C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe" build -f BookingService/Dockerfile -t %BOOKING_IMAGE%:%BUILD_NUMBER% .'
            }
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
