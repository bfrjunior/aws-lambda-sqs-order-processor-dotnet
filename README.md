# 📦 Order Processor — SNS + SQS + Lambda + DLQ + .NET 8

Sistema de processamento de pedidos serverless usando Amazon SNS, SQS, Lambda com trigger e Dead Letter Queue.

---

## 🎯 O que foi construído

| Serviço | Responsabilidade |
|---------|-----------------|
| **OrdersApi** | Recebe pedidos e publica no SNS |
| **OrderProcessorLambda** | Triggerizado pelo SQS, processa pedidos e reporta falhas |

---

## 🏗️ Arquitetura

```
POST /orders (OrdersApi)
      │
      ▼
  SNS Topic (orders-topic)
      │  fan-out — permite múltiplos subscribers
      ▼
  SQS Queue (orders-queue)
      │  Lambda faz polling automaticamente
      ▼
  Lambda (order-processor)
      │
      ├── Pedido válido (quantity > 0)
      │   └── Processa e remove da fila ✅
      │
      └── Pedido inválido (quantity <= 0)
          └── Reporta BatchItemFailure
              └── Após 3 tentativas → DLQ (orders-dlq) ☠️
```

---

## 🛠️ Stack

| Tecnologia | Uso |
|------------|-----|
| .NET 8 Minimal API | OrdersApi |
| .NET 8 Lambda | OrderProcessorLambda |
| Amazon SNS | Publicação de pedidos (fan-out) |
| Amazon SQS Standard | Fila de pedidos |
| SQS Lambda Trigger | Aciona o Lambda automaticamente |
| Dead Letter Queue | Captura pedidos que falharam 3x |
| CloudWatch | Logs do Lambda |

---

## 📁 Estrutura

```
lambda-order-processor/
├── README.md
├── OrderProcessor.sln
└── src/
    ├── OrdersApi/              ← publica no SNS
    └── OrderProcessorLambda/   ← consome SQS, processa pedidos
```

---

## 📨 Fluxo de mensagem

A mensagem publicada no SNS chega no Lambda dentro de um envelope:

```json
// Envelope SNS (body da mensagem SQS)
{
  "Message": "{\"OrderId\":\"...\",\"ProductName\":\"Notebook\",...}"
}
```

O Lambda extrai o campo `Message` e deserializa o pedido.

---

## ☁️ Infraestrutura AWS

| Recurso | Nome | Detalhe |
|---------|------|---------|
| SNS Topic | `orders-topic` | Standard |
| SQS Queue | `orders-queue` | Standard, DLQ configurada |
| SQS DLQ | `orders-dlq` | Max receives: 3 |
| Lambda | `order-processor` | dotnet8, 256MB, timeout 30s |
| Lambda Trigger | SQS → Lambda | Batch size: 5, Report batch item failures: ✅ |
| IAM Role | `order-processor-lambda-role` | BasicExecution + SQSFullAccess |

---

## 🚀 Como rodar

**Pré-requisitos:** .NET 8 SDK, credenciais AWS

```bash
# Subir a API
cd src/OrdersApi
dotnet run

# Enviar pedido válido
curl -X POST "http://localhost:5193/orders" \
  -H "Content-Type: application/json" \
  -d '{"customerEmail":"user@email.com","productName":"Notebook","quantity":2,"totalAmount":4500.00}'

# Enviar pedido inválido (vai para DLQ)
curl -X POST "http://localhost:5193/orders" \
  -H "Content-Type: application/json" \
  -d '{"customerEmail":"user@email.com","productName":"Inválido","quantity":0,"totalAmount":0}'
```

**Deploy do Lambda:**
```bash
cd src/OrderProcessorLambda
dotnet-lambda deploy-function
```

---

## 🔑 Conceitos demonstrados

**Batch Item Failure** — o Lambda reporta apenas as mensagens que falharam, não o batch inteiro. As mensagens válidas são removidas da fila normalmente.

**Dead Letter Queue** — após 3 tentativas sem sucesso, a mensagem é movida para a DLQ para análise manual.

**SNS Envelope** — mensagens publicadas via SNS chegam no Lambda dentro de um envelope JSON com campo `Message` contendo o payload real.

---