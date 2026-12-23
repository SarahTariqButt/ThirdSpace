# ThirdSpace

### A Community-Driven Social Networking Platform

ThirdSpace is an ASP.NET Core MVC web application designed to bring people together through online communities, social interactions, discussions, and marketplace listings.

The platform provides users with a space to connect, share content, communicate, and participate in communities while offering administrators tools to manage users, posts, and platform activity.

---

## Features

### 1. User Authentication & Authorization
- User registration and login.
- Secure authentication using ASP.NET Core Identity.
- Role-based authorization with Admin and User roles.
- Claims-based identity.
- Policy-based authorization.
- Resource-based authorization for post ownership.
- Account suspension and access restrictions.

### 2. Social Networking
- Create, edit, and delete posts.
- Upload images with posts.
- Like and unlike posts.
- View users who liked a post.
- Add, edit, and delete comments.
- Interact with community posts.
- View user profiles and profile pictures.

### 3. Communities
- Browse available communities.
- Join and participate in communities.
- View community discussions.
- Create and interact with community posts.
- Manage community memberships.

### 4. Marketplace
- Create marketplace listings.
- Browse available listings.
- Manage personal listings.
- View listings created by other users.
- Search and explore marketplace content.

### 5. Messaging & Notifications
- Real-time chat using SignalR.
- Real-time notifications.
- Notification management.
- Chat message read-status tracking.

### 6. Administration Dashboard
- Dashboard with platform statistics.
- User management.
- Suspend and reactivate accounts.
- Post management.
- Community management.
- Suspension appeal management.
- Platform activity visualization.

### 7. Security & Middleware
- Custom request logging middleware.
- HTTPS redirection.
- Exception handling.
- HSTS security.
- Authentication and authorization middleware.
- Session management.
- Identity security-stamp validation.

### 8. Caching
- In-memory caching infrastructure using ASP.NET Core IMemoryCache.

---

## Technologies Used

| Technology | Purpose |
|---|---|
| ASP.NET Core 8 MVC | Backend framework |
| C# | Programming language |
| Entity Framework Core | ORM and database operations |
| SQL Server | Database |
| ASP.NET Core Identity | Authentication and user management |
| SignalR | Real-time communication |
| Bootstrap | Responsive UI |
| HTML5 & CSS3 | Frontend development |
| JavaScript | Client-side interactions |
| LINQ | Data querying |
| Git & GitHub | Version control |
| Microsoft Azure | Cloud deployment |

---

## Project Architecture

The project follows a layered structure to maintain separation of concerns.

```text
ThirdSpace/
│
├── Areas/
│   ├── Admin/
│   └── Identity/
│
├── Authorization/
│
├── Controllers/
│
├── Data/
│   └── Migrations/
│
├── Helpers/
│
├── Hubs/
│
├── Interfaces/
│
├── Middleware/
│   └── RequestLoggingMiddleware.cs
│
├── Models/
│
├── Repositories/
│
├── Security/
│
├── Services/
│
├── ViewComponents/
│
├── ViewModels/
│
├── Views/
│
├── wwwroot/
│   ├── css/
│   ├── js/
│   ├── images/
│   └── uploads/
│
├── Program.cs
│
└── ThirdSpace.csproj
```

---

## Getting Started

### Prerequisites

Before running the project, ensure you have:

- Visual Studio 2022.
- .NET 8 SDK.
- SQL Server.
- SQL Server Management Studio (SSMS), optional.
- Entity Framework Core CLI tools.

### 1. Clone the Repository

```bash
git clone https://github.com/SarahTariqButt/ThirdSpace.git
```

### 2. Navigate to the Project

```bash
cd ThirdSpace
```

If the solution is in the repository root, open:

```bash
ThirdSpace.sln
```

### 3. Configure the Database

Update the `DefaultConnection` connection string in your local configuration.

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=ThirdSpaceDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Use your own SQL Server connection details.

Do not commit database passwords or production secrets to GitHub.

### 4. Restore Dependencies

```bash
dotnet restore
```

### 5. Apply Database Migrations

From the directory containing `ThirdSpace.csproj`, execute:

```bash
dotnet ef database update
```

### 6. Build the Project

```bash
dotnet build
```

### 7. Run the Application

```bash
dotnet run
```

Open the local URL displayed in the terminal.

---

## Authorization

ThirdSpace implements multiple authorization approaches:

- **Role-based authorization:** Restricts administrative functionality to users with the Admin role.
- **Claims-based authorization:** Uses identity claims to identify authenticated users.
- **Policy-based authorization:** Defines reusable authorization rules.
- **Resource-based authorization:** Checks ownership before allowing users to edit or delete their posts.

---

## Real-Time Communication

SignalR is used to support real-time functionality, including:

- Chat communication.
- Notifications.
- Message read-status updates.

---

## Custom Middleware

ThirdSpace includes custom request logging middleware.

It records:

- HTTP request methods.
- Requested URL paths.
- HTTP response status codes.
- Request processing duration.
- Exceptions occurring during request processing.

This helps with application monitoring and debugging.

---

## Deployment

The application is configured for deployment using Microsoft Azure.

The GitHub repository can be connected to Azure App Service for automated deployment when the deployment workflow is configured.

Production deployment requires appropriate database configuration, environment variables, and secure application settings.

---

## Testing

The solution includes a separate `ThirdSpace.Tests` project for testing application functionality.

The tests cover areas such as:

- Authorization policies.
- Repository CRUD operations.
- Migration and interaction functionality.
- Suspension and appeal models.
- Suspension persistence.

Run the tests using:

```bash
dotnet test
```

---

## Future Enhancements

Potential improvements include:

- Advanced recommendation systems.
- Enhanced community analytics.
- Improved search and filtering.
- Additional moderation tools.
- Expanded user engagement analytics.

---

## Author

**Sarah Tariq**

Project: ThirdSpace

Framework: ASP.NET Core 8 MVC

---

*ThirdSpace – Connect, Communicate, and Build Communities.*
