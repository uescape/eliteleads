# Integration Testing Setup Guide

**Date**: April 23, 2026  
**Phase**: Phase F Integration Testing  
**Status**: Ready to begin

---

## Overview

This guide provides step-by-step instructions for setting up and running integration tests for Phase F CSV Import functionality.

## Prerequisites

### Software Requirements
- SQL Server 2019+ or LocalDB
- .NET 10.0 SDK
- Node.js 22+ and npm 11+
- Angular CLI 20+
- Git

### Database Setup
- Database server running and accessible
- Administrative access to create databases
- Connection string configured

## Step 1: Database Configuration

### 1.1 Update Connection String

Edit `EliteLeads.API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=YOUR_SERVER;Initial Catalog=EliteLeadsDB_Dev;Integrated Security=True;Encrypt=False;TrustServerCertificate=True"
  }
}
```

**Options**:
- **LocalDB**: `(localdb)\\mssqllocaldb`
- **Named Instance**: `SERVERNAME\\INSTANCENAME`
- **SQL Server Express**: `localhost\\SQLEXPRESS`

### 1.2 Run Database Migrations

```bash
cd EliteLeads.API

# Update database with all migrations
dotnet ef database update

# Verify migration success
# You should see: "Done. 0 Errors."
```

**Expected Database Tables** (check in SQL Server):
```
ImportLogs
ApiKeys
OutboundCredentials
WebhookConfigs
WebhookLogs
SourceMappings
[...other tables from previous phases...]
```

### 1.3 Seed Test Data (Optional)

Create a seed script or use the existing `Program.cs` seeding if available:

```csharp
// In EliteLeads.API/Program.cs
// Ensure test users and roles are seeded
```

## Step 2: Backend API Verification

### 2.1 Start Backend API

```bash
cd EliteLeads.API
dotnet run

# Expected output:
# info: Microsoft.Hosting.Lifetime[14]
#       Now listening on: https://localhost:7100
```

### 2.2 Verify API Health

```bash
# Test health endpoint
curl -X GET https://localhost:7100/health

# Expected response:
# {"status": "Healthy"}
```

### 2.3 Generate JWT Token for Testing

```bash
# POST to /api/auth/login with test credentials
curl -X POST https://localhost:7100/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@example.com",
    "password": "AdminPassword123"
  }'

# Response will include: { "token": "eyJhbGc..." }
# Save this token for testing
```

### 2.4 Test Import Endpoint

```bash
# Create test CSV file: test.csv
echo "FirstName,LastName,Email,Phone
John,Doe,john@example.com,555-0001
Jane,Smith,jane@example.com,555-0002
Bob,Johnson,bob@example.com,555-0003" > test.csv

# Upload CSV
curl -X POST https://localhost:7100/api/import/upload \
  -H "Authorization: Bearer YOUR_TOKEN_HERE" \
  -F "file=@test.csv"

# Expected response:
# {
#   "success": true,
#   "data": {
#     "totalRows": 3,
#     "succeeded": 3,
#     "failed": 0,
#     "importId": 1
#   },
#   "message": "Import completed"
# }
```

### 2.5 Verify Data in Database

```sql
-- Check ImportLogs table
SELECT TOP 10 * FROM ImportLogs ORDER BY ImportId DESC;

-- Verify leads were created
SELECT TOP 10 * FROM Leads ORDER BY CreatedAt DESC;

-- Check import counts
SELECT 
  ImportId,
  FileName,
  TotalRecords,
  SuccessfulRecords,
  FailedRecords,
  Status
FROM ImportLogs
WHERE UserId = 1;
```

## Step 3: Frontend Setup and Testing

### 3.1 Install Dependencies

```bash
cd frontend/eliteleads-ui
npm install
```

### 3.2 Start Angular Dev Server

```bash
ng serve --open

# This will:
# 1. Compile the Angular app
# 2. Start dev server on http://localhost:4200
# 3. Open browser automatically
```

### 3.3 Navigate to Data Integration

In browser:
```
http://localhost:4200/data/import
```

### 3.4 Login

```
Email: admin@example.com
Password: AdminPassword123
```

### 3.5 Manual Test CSV Import

**Steps**:
1. Go to `/data/import` (Bulk Import Hub)
2. Create CSV file with headers:
   ```
   FirstName,LastName,Email,Phone
   Test,User1,test1@example.com,555-1111
   Test,User2,test2@example.com,555-2222
   ```
3. Drag file to upload area or click to select
4. Click "Import" button
5. Verify results display:
   - Success count
   - Failure count
   - Import ID

### 3.6 Check Import History

**Steps**:
1. Scroll down to "Import History" table
2. Verify recent imports are displayed
3. Check pagination works
4. Click retry on partial import if available

### 3.7 Test Other Data Integration Screens

**API Configuration** (`/data/api-config`):
- Create API key
- Verify key generated
- Revoke key

**Webhook Monitor** (`/data/webhooks`):
- Create webhook
- Add event types
- View webhook logs

**Source Mapping** (`/data/source-mapping`):
- Create source mapping
- Configure column mappings

## Step 4: Automated Integration Tests

### 4.1 Create Test Project (Optional)

```bash
cd EliteLeads.Application.Tests
dotnet new xunit
```

### 4.2 Sample Import Service Test

```csharp
using Xunit;
using Moq;
using EliteLeads.Application.Services;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;

public class ImportServiceTests
{
    private readonly Mock<IRepository<Lead>> _leadRepoMock;
    private readonly Mock<IRepository<ImportLog>> _importLogRepoMock;
    private readonly ImportService _service;

    public ImportServiceTests()
    {
        _leadRepoMock = new Mock<IRepository<Lead>>();
        _importLogRepoMock = new Mock<IRepository<ImportLog>>();
        _service = new ImportService(
            _importLogRepoMock.Object,
            _leadRepoMock.Object,
            null, // ISourceMappingService
            null  // IDbContext
        );
    }

    [Fact]
    public async Task ImportCsvAsync_WithValidFile_CreatesLeads()
    {
        // Arrange
        var fileContent = "FirstName,LastName,Email\nJohn,Doe,john@example.com";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(fileContent));
        var file = new FormFile(stream, 0, stream.Length, "file", "test.csv");

        // Act
        var result = await _service.ImportCsvAsync(null, 1, file);

        // Assert
        Assert.True(result.Succeeded > 0);
        _leadRepoMock.Verify(r => r.AddAsync(It.IsAny<Lead>()), Times.Once);
    }
}
```

### 4.3 Run Tests

```bash
cd EliteLeads.API
dotnet test
```

## Step 5: Error Scenarios Testing

### 5.1 Empty File

```bash
# Create empty file
touch empty.csv

# Try to upload
curl -X POST https://localhost:7100/api/import/upload \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -F "file=@empty.csv"

# Expected: BadRequest with "File is empty" message
```

### 5.2 Invalid CSV Format

```bash
# Create malformed CSV
echo "FirstName,LastName,Email
John,Doe,john@example" > invalid.csv

# Without closing quote - should still work
# CSV parser is tolerant of formatting issues
```

### 5.3 Missing Required Fields

```bash
# Create CSV with missing names
echo "Email,Phone
test1@example.com,555-0001
test2@example.com,555-0002" > no-names.csv

# Upload - should fail both rows
# (FirstName and LastName are required)
```

### 5.4 Large File

```bash
# Generate large CSV (10,000 rows)
python3 << 'EOF'
with open('large.csv', 'w') as f:
    f.write('FirstName,LastName,Email,Phone\n')
    for i in range(10000):
        f.write(f'First{i},Last{i},test{i}@example.com,555-{i:04d}\n')
EOF

# Upload and monitor performance
# Should complete in < 30 seconds
```

## Step 6: Multi-Tenant Testing

### 6.1 Create Multiple Test Agencies

```sql
-- Create test agencies
INSERT INTO Agencies (AgencyName, IsActive, CreatedAt)
VALUES 
  ('Agency A', 1, GETDATE()),
  ('Agency B', 1, GETDATE());

-- Create users for each agency
INSERT INTO Users (Email, NormalizedEmail, UserName, NormalizedUserName, AgencyId)
VALUES
  ('userA@agency-a.com', 'USERA@AGENCY-A.COM', 'userA', 'USERA', 1),
  ('userB@agency-b.com', 'USERB@AGENCY-B.COM', 'userB', 'USERB', 2);
```

### 6.2 Test Isolation

```bash
# Get token for User A
curl -X POST https://localhost:7100/api/auth/login \
  -d '{"email": "userA@agency-a.com", "password": "Password123"}'

# Token_A = response token

# Get token for User B
curl -X POST https://localhost:7100/api/auth/login \
  -d '{"email": "userB@agency-b.com", "password": "Password123"}'

# Token_B = response token

# Upload CSV as User A
curl -X POST https://localhost:7100/api/import/upload \
  -H "Authorization: Bearer Token_A" \
  -F "file=@test.csv"
# Returns ImportId=1

# Get history as User A
curl -X GET https://localhost:7100/api/import/history \
  -H "Authorization: Bearer Token_A"
# Should see ImportId=1

# Get history as User B
curl -X GET https://localhost:7100/api/import/history \
  -H "Authorization: Bearer Token_B"
# Should NOT see ImportId=1 (empty list)

# Try to access User A's import as User B
curl -X POST https://localhost:7100/api/import/1/retry \
  -H "Authorization: Bearer Token_B"
# Should return 404 or 403
```

## Step 7: Performance Testing

### 7.1 Benchmark Setup

```bash
# Install Apache Bench
# On Windows: use ApacheBench standalone
# On Linux: sudo apt-get install apache2-utils

# Create performance test script
ab -n 100 -c 10 \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -p test.csv \
  -T "multipart/form-data" \
  https://localhost:7100/api/import/upload
```

### 7.2 Metrics to Monitor

- **Response Time**: Should be < 5s for 1000 records
- **CPU Usage**: Should not exceed 80%
- **Memory Usage**: Should not grow unbounded
- **Database Connections**: Should be returned to pool

## Step 8: Documentation Testing

### 8.1 Verify API Documentation

```bash
# Check Swagger/OpenAPI documentation
https://localhost:7100/swagger

# Verify all endpoints are documented:
# - GET /api/import/history
# - POST /api/import/upload
# - POST /api/import/{id}/retry
```

### 8.2 Check Frontend Routes

```bash
# All routes should work:
http://localhost:4200/data/api-config
http://localhost:4200/data/webhooks
http://localhost:4200/data/import
http://localhost:4200/data/source-mapping
```

## Troubleshooting

### Database Connection Issues

```
Error: Cannot open database "EliteLeadsDB_Dev"
Solution: Create database first or use LocalDB
```

### Port Already in Use

```bash
# Backend (7100)
netstat -ano | findstr :7100
taskkill /PID <PID> /F

# Frontend (4200)
netstat -ano | findstr :4200
taskkill /PID <PID> /F
```

### JWT Token Expired

```bash
# Token expires after 1 hour by default
# Get new token with login request
```

### CSV Parse Errors

```
Error: Invalid CSV format
Solution: Ensure proper quoting and escaping
```

## Checklist

- [ ] Database configured and migrations run
- [ ] Test data seeded (users, agencies)
- [ ] Backend API starts without errors
- [ ] Health endpoint responds
- [ ] JWT token generation works
- [ ] CSV import endpoint returns success
- [ ] Leads created in database
- [ ] Frontend builds successfully
- [ ] Data import screen loads
- [ ] CSV file upload works
- [ ] Import history displays
- [ ] Multi-tenant isolation verified
- [ ] Error scenarios tested
- [ ] Performance benchmarks completed
- [ ] All documentation verified

## Next Steps

After completing integration tests:

1. **Fix any issues found** during testing
2. **Document test results** with screenshots/logs
3. **Create test fixtures** for automated testing
4. **Set up CI/CD pipeline** for automated tests
5. **Prepare for UAT** with real users
6. **Optimize performance** if needed
7. **Security audit** of import feature
8. **Plan Phase G** enhancements

## Support

For issues or questions:
1. Check error logs in API output
2. Review browser console (F12)
3. Check database query results
4. Review API request/response in Network tab
5. Consult Phase F documentation files

---

**Last Updated**: April 23, 2026  
**Test Plan Reference**: `docs/PHASE_F_CSV_IMPORT_TEST_PLAN.md`  
**Status**: Ready for integration testing
