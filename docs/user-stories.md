# User Stories

## Epic: Product Management System

A user can access an authentication experience and manage products through an Angular frontend backed by JWT-protected ASP.NET Core APIs and SQL Server.

## Feature: User Authentication

### User Registration

**As a** visitor,  
**I want** to create an account with my name, email, and password,  
**so that** I can sign in and access product management.

**Acceptance criteria**

- The registration form requires name, valid email, and password.
- The name is required and has a maximum length of 200 characters.
- The email must be valid; it is trimmed and normalized to lowercase before storage.
- The password is required and must contain at least eight characters.
- A successful registration returns HTTP `201 Created` and does not expose the user's password hash.
- A duplicate normalized email returns HTTP `409 Conflict`.
- Missing or invalid required values return HTTP `400 Bad Request`.
- After successful registration, the Angular application displays confirmation and redirects to login.

### User Login

**As a** registered user,  
**I want** to sign in with my email and password,  
**so that** I receive access to the protected product features.

**Acceptance criteria**

- The login form requires a valid email and non-empty password.
- The email is trimmed and normalized to lowercase before lookup.
- Successful credentials return HTTP `200 OK` with a user identity, JWT access token, and expiration.
- Unknown email or incorrect password returns HTTP `401 Unauthorized` with a generic invalid-credentials response.
- Missing or malformed values return HTTP `400 Bad Request`.
- The Angular application stores the returned session and routes the user to `/products`.
- The session is removed and the user is redirected to login after logout or expiration.
- Protected frontend routes redirect unauthenticated or expired sessions to login.

## Feature: Product Management

All product operations require an HTTP `Authorization: Bearer <token>` header. A missing or invalid token is rejected with HTTP `401 Unauthorized`.

### Create Product

**As an** authenticated user,  
**I want** to create a product,  
**so that** it is included in the catalog and inventory.

**Acceptance criteria**

- The create form requires name, price, and stock.
- Product name is required and cannot exceed 100 characters.
- Description is optional and cannot exceed 2,000 characters.
- Price must be greater than `0`.
- Stock must be a whole number greater than or equal to `0`.
- Whitespace-only names and descriptions are handled according to validation; a whitespace-only description is stored as `null`.
- Successful creation returns HTTP `201 Created` and the created product representation.
- Invalid product values return HTTP `400 Bad Request`.
- The Angular catalog reloads after creation and displays a success notification.

### View Product

**As an** authenticated user,  
**I want** to view products and product details,  
**so that** I can inspect the catalog and inventory.

**Acceptance criteria**

- An authenticated request to the product list returns HTTP `200 OK` with the products available in SQL Server.
- Each representation includes identifier, name, description, price, stock, and creation timestamp.
- The Angular catalog displays products and calculated total units and inventory value.
- An authenticated request to a product identifier returns HTTP `200 OK` for an existing product.
- An unknown identifier or a request for an identifier not present in the database returns HTTP `404 Not Found`.
- Product detail routes require authentication and display a loading or not-found state as applicable.
- Missing or invalid bearer authentication returns HTTP `401 Unauthorized`.

### Update Product

**As an** authenticated user,  
**I want** to update an existing product,  
**so that** its name, description, price, or stock remains accurate.

**Acceptance criteria**

- The edit form starts with the selected product's current values.
- The same name, description, price, and stock validation rules used for creation apply to updates.
- A successful update returns HTTP `200 OK` with the updated product representation.
- Updating an unknown product identifier returns HTTP `404 Not Found`.
- Invalid values return HTTP `400 Bad Request`.
- Missing or invalid bearer authentication returns HTTP `401 Unauthorized`.
- The Angular catalog reloads after a successful update and displays a success notification.

### Delete Product

**As an** authenticated user,  
**I want** to delete a product,  
**so that** obsolete inventory is removed from the catalog.

**Acceptance criteria**

- The Angular application asks the user to confirm deletion before sending the request.
- A successful delete returns HTTP `204 No Content`.
- Deleting an unknown product identifier returns HTTP `404 Not Found`.
- Missing or invalid bearer authentication returns HTTP `401 Unauthorized`.
- The Angular catalog reloads after a successful delete and displays a success notification.
- Cancellation of the Angular confirmation leaves the product unchanged.
