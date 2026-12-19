
pipeline {
    agent any

    options {
        timestamps()
    }

    environment {
        BOOKING_IMAGE = 'shahd1s/4082-booking-service'
        CAPACITY_IMAGE = 'shahd1s/4082-ticket-capacity-service'
        DOCKER_EXE = 'C:/Users/Shahoda/AppData/Local/Programs/DockerDesktop/resources/bin/docker.exe'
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
                bat '"%DOCKER_EXE%" version'

                bat '"%DOCKER_EXE%" build -f TicketCapacityService/Dockerfile -t %CAPACITY_IMAGE%:%BUILD_NUMBER% .'

                bat '"%DOCKER_EXE%" build -f BookingService/Dockerfile -t %BOOKING_IMAGE%:%BUILD_NUMBER% .'
            }
        }

        stage('Docker Push') {
            steps {
                withCredentials([usernamePassword(
                    credentialsId: 'dockerhub-creds-new',
                    usernameVariable: 'DOCKERHUB_USER',
                    passwordVariable: 'DOCKERHUB_TOKEN'
                )]) {
                    powershell '''
                        $env:DOCKERHUB_TOKEN | & $env:DOCKER_EXE login -u $env:DOCKERHUB_USER --password-stdin

                        if ($LASTEXITCODE -ne 0) {
                            exit 1
                        }

                        & $env:DOCKER_EXE push "$env:CAPACITY_IMAGE:$env:BUILD_NUMBER"

                        if ($LASTEXITCODE -ne 0) {
                            exit 1
                        }

                        & $env:DOCKER_EXE push "$env:BOOKING_IMAGE:$env:BUILD_NUMBER"

                        if ($LASTEXITCODE -ne 0) {
                            exit 1
                        }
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
