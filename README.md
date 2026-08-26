git # File Upload & Asynchronous Processing Architecture

## 1. Overview

This project implements an Azure-based document upload and asynchronous processing architecture.

The system separates **file storage**, **message-based processing**, and **document metadata persistence** into independent Azure services.

The architecture consists of:

* ASP.NET Core Web API
* Azure Blob Storage
* Azure Queue Storage
* Azure Functions
* Azure Table Storage
* SAS-based Blob access

The API is responsible for receiving and storing uploaded files and publishing a message to Azure Queue Storage. The Azure Function consumes the queue message asynchronously and persists document metadata to Table Storage.

---

## 2. High-Level Architecture

```text
                         ┌─────────────────────┐
                         │       Client        │
                         └──────────┬──────────┘
                                    │
                                    │ HTTP Upload
                                    ▼
                         ┌─────────────────────┐
                         │   ASP.NET Core API  │
                         │                     │
                         │ File Upload         │
                         │ SAS Generation      │
                         │ Queue Publishing    │
                         └───────┬───────┬─────┘
                                 │       │
                    File Upload  │       │ Queue Message
                                 │       │
                                 ▼       ▼
                     ┌──────────────┐  ┌──────────────────┐
                     │ Azure Blob   │  │ Azure Queue      │
                     │ Storage      │  │ Storage          │
                     │              │  │                  │
                     │ Documents    │  │ File Processing  │
                     └──────┬───────┘  └────────┬─────────┘
                            │                    │
                            │ SAS URL            │ Queue Trigger
                            │                    │
                            ▼                    ▼
                     ┌─────────────────────────────────┐
                     │        Azure Function            │
                     │                                 │
                     │     Queue-triggered processing  │
                     └────────────────┬────────────────┘
                                      │
                                      │ Metadata
                                      ▼
                              ┌──────────────────┐
                              │ Azure Table      │
                              │ Storage          │
                              │                  │
                              │ Documents        │
                              └──────────────────┘
```

---

## 3. Request Flow

### Step 1 — Client uploads a document

The client sends the document to the ASP.NET Core Web API.

```text
Client → ASP.NET Core API
```

The API handles the upload request and is responsible for coordinating the initial storage operation.

---

### Step 2 — File is uploaded to Blob Storage

The API uploads the document to the configured Azure Blob Storage container.

```text
ASP.NET Core API
       │
       ▼
Azure Blob Storage
       │
       └── documents/
```

The Blob container is kept private.

The application does not expose the storage container publicly.

---

## 4. SAS-Based Blob Access

Because the Blob Storage container is private, clients cannot access blobs directly without authorization.

The API generates a **Shared Access Signature (SAS)** when controlled access to a blob is required.

The resulting URL provides temporary access to the specific blob.

```text
Client
   │
   │ Request blob access
   ▼
ASP.NET Core API
   │
   │ Generate SAS
   ▼
Private Blob
   │
   │ Temporary SAS URL
   ▼
Client
```

### Security Characteristics

The SAS URL:

* Provides time-limited access.
* Can be scoped to a specific blob.
* Does not expose the Storage Account access key.
* Allows the Blob container to remain private.
* Expires after the configured validity period.

This provides controlled access to stored documents without making the entire container public.

---

# 5. Queue-Based Processing

After successfully uploading the document to Blob Storage, the API publishes a message to Azure Queue Storage.

```text
ASP.NET Core API
       │
       ├── Upload document
       │
       ▼
Azure Blob Storage
       │
       │
       └───────────────┐
                       │
                       ▼
               Azure Queue Storage
```

The queue acts as an asynchronous boundary between the API and downstream document processing.

This means the API does not need to perform all document-processing operations during the original HTTP request.

---

## 6. Why Queue Storage Was Introduced

The original architecture used a Blob Trigger directly on the Azure Function.

```text
Blob Storage
      │
      ▼
Blob Trigger
      │
      ▼
Azure Function
```

The architecture was changed to use Queue Storage:

```text
Blob Storage
      │
      │
      └──────────────┐
                     │
                     ▼
              Queue Storage
                     │
                     ▼
              Queue Trigger
                     │
                     ▼
              Azure Function
```

This introduces a clear asynchronous processing boundary.

### Benefits

* Decouples file upload from downstream processing.
* Allows the API to complete the upload request without waiting for processing.
* Provides queue-based buffering.
* Allows processing to occur asynchronously.
* Makes the architecture easier to extend with additional processing stages.
* Reduces direct coupling between Blob Storage events and processing logic.

---

# 7. Azure Function

The Azure Function runs using the **Queue Trigger**.

The Function is no longer triggered directly by Blob Storage.

```csharp
[QueueTrigger(
    "your-queue-name",
    Connection = "AzureQueueStorage")]
string message
```

The trigger monitors the configured Azure Storage Queue.

When a message becomes available, Azure Functions invokes the function automatically.

```text
Queue Message
      │
      ▼
Queue Trigger
      │
      ▼
Azure Function
      │
      ▼
Document Processing
```

---

# 8. Document Metadata Persistence

The Azure Function processes the queue message and persists document metadata to Azure Table Storage.

The `Documents` table stores information associated with uploaded documents.

Example metadata includes:

```text
PartitionKey
RowKey
FileName
BlobName
Size
ContentType
UploadedAt
```

The processing flow is:

```text
Queue Message
      │
      ▼
Azure Function
      │
      ├── Extract document information
      │
      ├── Process document
      │
      └── Persist metadata
                  │
                  ▼
          Azure Table Storage
```

---

# 9. End-to-End Flow

The complete architecture can be represented as:

```text
┌──────────┐
│  Client  │
└────┬─────┘
     │
     │ Upload
     ▼
┌──────────────────┐
│ ASP.NET Core API │
└────┬─────────┬───┘
     │         │
     │         │ Publish message
     │         ▼
     │    ┌─────────────────┐
     │    │ Azure Queue     │
     │    │ Storage         │
     │    └───────┬─────────┘
     │            │
     │            │ Queue Trigger
     │            ▼
     │    ┌─────────────────┐
     │    │ Azure Function  │
     │    └───────┬─────────┘
     │            │
     │            │ Save metadata
     │            ▼
     │    ┌─────────────────┐
     │    │ Azure Table     │
     │    │ Storage         │
     │    └─────────────────┘
     │
     │ Upload file
     ▼
┌──────────────────┐
│ Azure Blob       │
│ Storage          │
│                  │
│ Private Container│
└────────┬─────────┘
         │
         │ SAS URL
         ▼
      Client
```

---

# 10. Service Responsibilities

| Component           | Responsibility                                                                  |
| ------------------- | ------------------------------------------------------------------------------- |
| Client              | Uploads documents and requests document access                                  |
| ASP.NET Core API    | Handles uploads, Blob Storage interaction, SAS generation, and queue publishing |
| Azure Blob Storage  | Stores the physical document files                                              |
| Azure Queue Storage | Provides asynchronous communication between the API and processing layer        |
| Azure Function      | Consumes queue messages and performs document processing                        |
| Azure Table Storage | Stores document metadata                                                        |

---

# 11. Configuration

The application uses configuration settings to connect to Azure resources.

Important settings include:

```text
AzureWebJobsStorage
AzureBlobStorage
AzureQueueStorage
AzureTableStorage
```

### AzureBlobStorage

Connection configuration used for Blob Storage operations.

### AzureQueueStorage

Connection configuration used by the Queue Trigger and queue operations.

### AzureTableStorage

Connection configuration used for document metadata persistence.

### AzureWebJobsStorage

Required by the Azure Functions runtime for its internal storage operations.

Secrets and connection strings should not be committed to source control.

Local development configuration should be maintained through:

```text
local.settings.json
```

Production configuration should be provided through Azure application settings or a managed secret/configuration solution.

---

# 12. Deployment Architecture

The ASP.NET Core API and Azure Function are deployed to Azure.

```text
                    Azure
                     │
        ┌────────────┴────────────┐
        │                         │
        ▼                         ▼
┌─────────────────┐      ┌─────────────────┐
│ API Hosting     │      │ Function App    │
│                 │      │                 │
│ ASP.NET Core    │      │ Queue Trigger   │
└────────┬────────┘      └────────┬────────┘
         │                        │
         └──────────┬─────────────┘
                    │
                    ▼
             Azure Storage
             Account
             ┌─────┼─────┐
             │     │     │
             ▼     ▼     ▼
           Blob  Queue  Table
```

---

# 13. Architectural Characteristics

### Asynchronous Processing

Queue Storage separates the upload operation from document processing.

### Loose Coupling

The API does not directly invoke the Azure Function.

The API only publishes a message.

### Durable File Storage

Documents are stored independently in Blob Storage.

### Secure File Access

Private blobs are accessed through time-limited SAS URLs.

### Event-Driven Processing

The Azure Function reacts to queue messages rather than continuously polling for new files.

### Independent Scaling

The API and Function can scale independently based on their respective workloads.

---

# 14. Current Architecture

The current implementation therefore follows:

```text
                 ┌─────────────┐
                 │   Client    │
                 └──────┬──────┘
                        │
                        ▼
                 ┌─────────────┐
                 │ ASP.NET API │
                 └──────┬──────┘
                        │
             ┌──────────┴──────────┐
             │                     │
             ▼                     ▼
      ┌─────────────┐       ┌─────────────┐
      │ Blob Storage│       │ Queue Storage│
      │   Private   │       │             │
      └──────┬──────┘       └──────┬──────┘
             │                     │
             │ SAS                 │ Queue Trigger
             ▼                     ▼
          Client            ┌──────────────┐
          Access            │Azure Function│
                            └──────┬───────┘
                                   │
                                   ▼
                            ┌──────────────┐
                            │ Table Storage│
                            └──────────────┘
```

This architecture provides a foundation for extending the application with additional asynchronous processing stages such as document validation, virus scanning, metadata extraction, notifications, or downstream system integration.
