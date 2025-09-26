# MyEcom API

A simple e-commerce backend API built with **ASP.NET Core Web API** using **Clean Architecture**.
This project supports user authentication using JWT, product management, and refresh token functionality.

---

## Table of Contents

* [Features](#features)
* [Technologies](#technologies)
* [Setup and Installation](#setup-and-installation)
* [Configuration](#configuration)
* [Running the Project](#running-the-project)
* [API Endpoints](#api-endpoints)

  * [Auth](#auth)
  * [Products](#products)
* [JWT Authentication](#jwt-authentication)
* [License](#license)

---

## Features

* User registration and login
* JWT-based authentication
* Refresh token support
* CRUD operations for products
* File upload for product images
* Swagger documentation with JWT support

---

## Technologies

* ASP.NET Core 7
* Entity Framework Core
* SQL Server
* JWT Authentication
* Swagger (OpenAPI)
* BCrypt for password hashing

---

## Setup and Installation

1. **Clone the repository**

```bash
git clone <repository-url>
cd MyEcom
```

2. **Open the solution** in Visual Studio or VS Code.

3. **Restore NuGet packages**

```bash
dotnet restore
```

4. **Update your connection string** in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=MyEcomDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

5. **Update JWT configuration** in `appsettings.json`:

```json
"Jwt": {
  "Key": "ThisIsASecretKeyForJwtDontShare123!",
  "Issuer": "MyEcom",
  "Audience": "MyEcomUsers"
}
```

---

## Running the Project

Run the API using Visual Studio or the command line:

```bash
dotnet run --project src/MyEcom.Api
```

* The API will be available at: `http://localhost:5163`
* Swagger UI: `http://localhost:5163/swagger/index.html`

---

## API Endpoints

### Auth

| Method | Endpoint             | Description                              | Body                                                                    |
| ------ | -------------------- | ---------------------------------------- | ----------------------------------------------------------------------- |
| POST   | `/api/Auth/register` | Register a new user                      | `{ "username": "user", "email": "user@user.com", "password": "1234" }` |
| POST   | `/api/Auth/login`    | Login and get access & refresh token     | `{ "username": "user", "password": "1234" }`                            |
| POST   | `/api/Auth/refresh`  | Refresh access token using refresh token | `{ "refreshToken": "token_here" }`                                      |

**Example Login Response:**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "eHG+vKBI3bhkRhg4SOi3OvMl62bk+hEc...",
  "success": true,
  "error": ""
}
```

---

### Products

All product endpoints require **Authorization: Bearer {accessToken}** header.

| Method | Endpoint             | Description                | Body                                       |
| ------ | -------------------- | -------------------------- | ------------------------------------------ |
| GET    | `/api/Products`      | Get all products           | -                                          |
| GET    | `/api/Products/{id}` | Get product by ID          | -                                          |
| POST   | `/api/Products`      | Create a new product       | `ProductFormDto` (with optional ImageFile) |
| PUT    | `/api/Products/{id}` | Update an existing product | `ProductFormDto` (with optional ImageFile) |
| DELETE | `/api/Products/{id}` | Delete a product           | -                                          |

**Example Product DTO:**

```csharp
public class ProductFormDto
{
    public string ProductCode { get; set; }
    public string Category { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    public int MinimumQuantity { get; set; }
    public double DiscountRate { get; set; }
    public IFormFile ImageFile { get; set; }
}
```

---

## JWT Authentication

* Access tokens are short-lived (15 minutes)
* Refresh tokens are long-lived (7 days)
* Use the access token in `Authorization` header for protected endpoints:

```http
Authorization: Bearer {accessToken}
```

* Example cURL request for protected endpoint:

```bash
curl -X GET "http://localhost:5163/api/Products" \
-H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

---

## License

This project is open-source and available under the MIT Lice
