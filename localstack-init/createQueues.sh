#!/bin/bash
echo "Criando filas SQS no LocalStack..."

# Dead Letter Queue (DLQ) — deve ser criada ANTES da fila principal
awslocal sqs create-queue \
  --queue-name proposal-processing-dlq \
  --attributes '{
    "MessageRetentionPeriod": "604800"
  }'

# Fila principal para processamento de propostas
awslocal sqs create-queue \
  --queue-name proposal-processing-queue \
  --attributes '{
    "VisibilityTimeout": "60",
    "MessageRetentionPeriod": "86400",
    "RedrivePolicy": "{\"deadLetterTargetArn\":\"arn:aws:sqs:us-east-1:000000000000:proposal-processing-dlq\",\"maxReceiveCount\":\"3\"}"
  }'

echo "Filas criadas com sucesso!"
awslocal sqs list-queues

