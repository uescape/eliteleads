# Phase 1 Token Optimization - Testing Guide

## Prerequisites

1. **Anthropic API Key**
   - Get your API key from [console.anthropic.com](https://console.anthropic.com)
   - Cost: ~$0.003 per 1K input tokens, ~$0.015 per 1K output tokens
   - API key format: `sk-ant-...`

2. **Local Configuration**
   - Open `EliteLeads.API/appsettings.Development.json`
   - Replace `YOUR_ANTHROPIC_API_KEY_HERE` with your actual API key:
     ```json
     {
       "Claude": {
         "ApiKey": "sk-ant-..."
       }
     }
     ```
   - **Important**: Never commit your API key to version control

3. **Database**
   - Ensure the database is initialized with all migrations
   - Run migrations if not already done:
     ```bash
     cd EliteLeads.API
     dotnet ef database update
     ```
   - The `TokenUsageLogs` table will be created by migration

## Running the API

```bash
cd EliteLeads.API
dotnet run
```

The API will start on `https://localhost:5001` (or the configured port).

## Testing the CSV Mapping Endpoint

### Step 1: Get Authentication Token

Before testing the CSV mapping endpoint, you need a JWT token. Create a test user and login:

**Option A: Use Swagger UI**
1. Navigate to https://localhost:5001/swagger
2. Click "Authorize" button (lock icon, top right)
3. Enter your JWT token (you'll get one from login endpoint)

**Option B: Get Token via cURL**

First, register a user:
```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "testuser@example.com",
    "password": "TestPassword123",
    "firstName": "Test",
    "lastName": "User"
  }'
```

Then, login to get the token:
```bash
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "testuser@example.com",
    "password": "TestPassword123"
  }'
```

The response will include a `token` field. Copy this token for the next steps.

### Step 2: Test CSV Mapping Endpoint

**Using Postman or Thunder Client:**

1. Create a new POST request
2. **URL**: `https://localhost:5001/api/data-integration/map-csv`
3. **Headers**:
   - `Content-Type: application/json`
   - `Authorization: Bearer <your-jwt-token>`

4. **Body** (JSON):
   ```json
   {
     "csvHeaders": [
       "First Name",
       "Last Name",
       "Email Address",
       "Phone Number",
       "Company",
       "Job Title",
       "Date Added"
     ]
   }
   ```

5. **Send** and check the response

**Expected Response (200 OK):**
```json
{
  "success": true,
  "data": [
    {
      "csvColumnName": "First Name",
      "eliteLeadsField": "FirstName",
      "dataType": "string",
      "confidenceScore": 0.99
    },
    {
      "csvColumnName": "Last Name",
      "eliteLeadsField": "LastName",
      "dataType": "string",
      "confidenceScore": 0.99
    },
    {
      "csvColumnName": "Email Address",
      "eliteLeadsField": "Email",
      "dataType": "email",
      "confidenceScore": 0.98
    },
    {
      "csvColumnName": "Phone Number",
      "eliteLeadsField": "PhoneNumber",
      "dataType": "phone",
      "confidenceScore": 0.97
    },
    {
      "csvColumnName": "Company",
      "eliteLeadsField": "CompanyName",
      "dataType": "string",
      "confidenceScore": 0.95
    },
    {
      "csvColumnName": "Job Title",
      "eliteLeadsField": "JobTitle",
      "dataType": "string",
      "confidenceScore": 0.98
    }
  ],
  "tokenUsage": {
    "inputTokens": 487,
    "outputTokens": 324,
    "totalTokens": 811
  }
}
```

**Using cURL:**

```bash
curl -X POST https://localhost:5001/api/data-integration/map-csv \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <jwt-token>" \
  -d '{
    "csvHeaders": ["First Name", "Last Name", "Email", "Phone", "Company"]
  }'
```

### Step 3: Verify Token Tracking

After calling the endpoint, verify that token usage was logged:

**Using SQL Server Management Studio (or sqlcmd):**

```sql
SELECT TOP 10 
    Id,
    UserId,
    OperationType,
    InputTokens,
    OutputTokens,
    Success,
    CreatedAt
FROM TokenUsageLogs
WHERE OperationType = 'csv_mapping'
ORDER BY CreatedAt DESC;
```

Expected results:
- `OperationType`: `csv_mapping`
- `InputTokens`: ~400-600 (approximate)
- `OutputTokens`: ~200-400 (approximate)
- `Success`: `1` (true)
- `CreatedAt`: Current UTC time

### Cost Calculation

For the example above (811 total tokens):
- Input cost: 487 tokens × ($0.003 / 1000) = $0.001461
- Output cost: 324 tokens × ($0.015 / 1000) = $0.00486
- **Total cost per mapping: ~$0.006321**

## Error Scenarios

### Error: "Claude API key not configured"

**Cause**: The API key is missing or incorrectly configured
**Fix**: 
1. Verify `Claude:ApiKey` is set in `appsettings.Development.json`
2. Ensure it starts with `sk-ant-`
3. Restart the API server

### Error: "Unauthorized (401)"

**Cause**: JWT token is missing, expired, or invalid
**Fix**:
1. Get a new token from the login endpoint
2. Ensure token is in `Authorization: Bearer <token>` format
3. Check token hasn't expired (default: 60 minutes)

### Error: "Invalid request or mapping failed (400)"

**Cause**: 
- CSV headers list is empty
- Request format is incorrect
- Claude API returned an error

**Fix**:
1. Verify request body contains `csvHeaders` array with values
2. Check API logs for detailed error message
3. Verify Claude API key is valid and account has credits

### Error: "An error occurred while mapping CSV headers (500)"

**Cause**: Unexpected server error
**Fix**:
1. Check API logs for stack trace
2. Verify database is accessible
3. Verify Claude API is reachable
4. Restart the API server

## Testing Scenarios

### Scenario 1: Common CSV Headers

```json
{
  "csvHeaders": [
    "First Name",
    "Last Name",
    "Email",
    "Phone",
    "Company Name",
    "Job Title"
  ]
}
```

**Expected**: All headers should map with high confidence (0.9+)

### Scenario 2: Unconventional Headers

```json
{
  "csvHeaders": [
    "FName",
    "LName",
    "EmailAddr",
    "Tel",
    "Org",
    "Position"
  ]
}
```

**Expected**: All headers should map with moderate confidence (0.7-0.9)

### Scenario 3: Mixed with Unmappable Headers

```json
{
  "csvHeaders": [
    "First Name",
    "Last Name",
    "Email",
    "Special Field #1",
    "Random Column",
    "Lead Score"
  ]
}
```

**Expected**: Only mappable headers should be included in response; unmappable fields are omitted

### Scenario 4: Empty Headers

```json
{
  "csvHeaders": []
}
```

**Expected**: 400 Bad Request with message "CSV headers list cannot be empty"

## Performance Metrics

Typical values for a single CSV mapping operation:
- **Input tokens**: 400-600 (depends on number of headers)
- **Output tokens**: 200-400 (depends on number of successful mappings)
- **Total cost**: $0.005 - $0.010 per operation
- **Processing time**: 1-3 seconds

## Next Steps (Phase 2)

After Phase 1 testing:

1. **Prompt Caching**: Implement prompt caching to reduce input token cost by 40%
   - Cache the system prompt since it's the same for all requests
   - Expected savings: ~200 tokens per request

2. **Batch Processing**: Implement batch operation to reduce API calls by 50%
   - Send multiple CSV mapping requests in a single API call
   - Expected savings: 40% reduction in overhead tokens

3. **Smart Filtering**: Skip unnecessary API calls
   - Cache previous mappings for common CSV headers
   - Return cached results when exact matches are found
   - Expected savings: 80% for repeated headers

4. **CSV Preview Enhancement**: Show token cost before user commits
   - Allow users to estimate cost before mapping
   - Build confidence in token optimization efforts

## Troubleshooting Checklist

- [ ] API key is set in `appsettings.Development.json`
- [ ] API key starts with `sk-ant-`
- [ ] JWT token is obtained via login endpoint
- [ ] JWT token is included in `Authorization: Bearer` header
- [ ] Database migrations are up to date
- [ ] `TokenUsageLogs` table exists in database
- [ ] Request body is valid JSON with `csvHeaders` array
- [ ] Anthropic API account has available credits
- [ ] Internet connection is available for Claude API calls
- [ ] API server is running and accessible on https://localhost:5001
