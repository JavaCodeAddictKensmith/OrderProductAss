"# My .NET 8 Project" 
OrderProduct API

A modular .NET 8 Web API for managing products, orders, authentication, and caching, built with best practices in mind such as repository pattern, caching (Redis), JWT authentication, Swagger docs, and layered architecture.

🚀 Technologies Used

.NET 8 Web API

Entity Framework Core 8 (with SQL Server provider)

ASP.NET Identity for user & role management

JWT Authentication (Microsoft.AspNetCore.Authentication.JwtBearer)

Redis (via StackExchange.Redis & IDistributedCache) for caching product data

Swagger (Swashbuckle.AspNetCore) for API documentation & testing

AutoMapper for DTO mapping

BCrypt.Net-Next for password hashing

Scrutor for service decoration (used to decorate product repository with caching)

⚙️ How to Run the Project
1. Clone Repository
git clone https://github.com/your-repo/orderproduct-api.git
cd orderproduct-api

2. Configure Databases & Redis

Update appsettings.json with your connection strings:


"ApiSettings": {
  "JwtOptions": {
    "Secret": "your-secret-key",
    "Issuer": "your-api",
    "Audience": "your-client"
  }
}

3. Run Migrations
dotnet ef database update --project OrderProduct.Infrastructure

4. Run Application
dotnet run


App runs at https://localhost:5001
 (or configured port).

📖 Testing with Swagger

Start the API.

Navigate to https://localhost:5001/swagger
.

Register a new user (/api/auth/register).

Log in (/api/auth/login) → Copy the JWT token.

Click Authorize in Swagger UI → paste:

Bearer <your_token>


Test secured endpoints like:

GET /api/products (supports Redis caching)

POST /api/orders

✅ Features Implemented

Authentication & Authorization

User registration & login with JWT

Role-based access (Admin / Customer)

Automatic role seeding on startup

Product Management

CRUD operations on products

Redis-backed caching for product details & product list

Order Management

Create and manage customer orders

Stock reservation with cache invalidation

Infrastructure & Architecture

Repository + Unit of Work pattern

EF Core migrations auto-applied on startup

Redis cache decorator for product repository

Swagger with JWT Bearer authentication

📌 Best Practices Followed

Separation of Concerns (Domain, Application, Infrastructure layers)

Dependency Injection for all services & repositories

Caching strategy with cache invalidation on writes/updates

Secure authentication with JWT & ASP.NET Identity

Seeded roles ensuring consistent environment setup
