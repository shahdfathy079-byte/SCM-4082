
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
                bat 'docker build -f TicketCapacityService/Dockerfile -t %CAPACITY_IMAGE%:%BUILD_NUMBER% .'
                bat 'docker build -f BookingService/Dockerfile -t %BOOKING_IMAGE%:%BUILD_NUMBER% .'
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
