# Phase F: CSV Import Feature - Integration Test Plan

## Overview
This document outlines the comprehensive testing strategy for the CSV import functionality implemented in Phase F of the EliteLeads project.

## 1. Backend API Testing

### 1.1 ImportService Tests

#### Test Case: CSV Parsing
- **File**: `ImportService.ImportCsvAsync()`
- **Scenarios**:
  - ✅ Valid CSV with standard headers (FirstName, LastName, Email, Phone)
  - ✅ CSV with alternative header names (First Name, first name, etc.)
  - ✅ CSV with missing optional fields (Company, Source)
  - ✅ CSV with partial data (only name and email)
  - ❌ Empty file (0 rows)
  - ❌ CSV with only headers (no data rows)
  - ❌ Malformed CSV (unmatched quotes, invalid format)
  - ❌ Non-CSV file (.xlsx, .txt, .json)

#### Test Case: Lead Creation
- **Path**: `ImportService.ImportCsvAsync() → LeadRepository.AddAsync()`
- **Scenarios**:
  - ✅ Create single lead from CSV row
  - ✅ Batch create multiple leads (10, 100, 1000 rows)
  - ✅ Assign OwnerId and StatusId correctly
  - ✅ Set CreatedAt and CreatedBy timestamps
  - ✅ Handle missing firstName but present lastName
  - ❌ Reject rows with both firstName and lastName empty
  - ❌ Handle duplicate email detection (if constraint exists)
  - ✅ Create with AgencyId for multi-tenant isolation

#### Test Case: Import Logging
- **Entity**: `ImportLog`
- **Scenarios**:
  - ✅ Log total records count
  - ✅ Log successful records count
  - ✅ Log failed records count
  - ✅ Calculate success percentage
  - ✅ Record import status (Success, Partial, Failed)
  - ✅ Capture error messages for failed rows
  - ✅ Store ImportTime with UTC datetime

### 1.2 API Endpoint Tests

#### GET /api/imports/history
- **Query Parameters**: `page=1, pageSize=20`
- **Expected Response**:
  ```json
  {
    "success": true,
    "data": {
      "items": [
        {
          "importId": 1,
          "fileName": "leads.csv",
          "importTime": "2026-04-23T...",
          "totalRecords": 50,
          "failedRecords": 2
        }
      ],
      "totalCount": 10
    }
  }
  ```
- **Scenarios**:
  - ✅ Retrieve import history for authenticated user
  - ✅ Apply pagination (page 1, 2, 3...)
  - ✅ Filter by agency if multi-tenant
  - ✅ Sort by ImportTime descending
  - ✅ Return empty list if no imports

#### POST /api/imports/csv
- **Form Data**: `file: [CSV file], columnMapId?: [number]`
- **Expected Response**: ImportResultDto with TotalRows, Succeeded, Failed, ImportId
- **Scenarios**:
  - ✅ Upload valid CSV file
  - ✅ Process and return result within 30 seconds
  - ✅ Validate file extension is .csv
  - ✅ Reject files > 10MB (if limit enforced)
  - ❌ Reject empty file
  - ❌ Reject non-CSV file
  - ✅ Apply column mapping if provided

#### POST /api/imports/{importId}/retry
- **Expected Behavior**: Retry failed/partial import
- **Scenarios**:
  - ✅ Fetch original import log
  - ✅ Return import result for retry
  - ❌ Return 404 if import not found
  - ❌ Return 403 if user doesn't own import

## 2. Frontend Integration Testing

### 2.1 Bulk Import Component
- **Component**: `bulk-import.component.ts/html`
- **Features**:
  - ✅ File input with .csv validation
  - ✅ File drag-and-drop support
  - ✅ Column mapping profile selector
  - ✅ Progress bar during upload
  - ✅ Success message with import summary
  - ✅ Error message with failed row details
  - ✅ Disable submit button while uploading
  - ✅ Clear form after successful import

### 2.2 Import History Component
- **Component**: `import-history.component.ts/html`
- **Features**:
  - ✅ Display paginated import history table
  - ✅ Show import status (Success, Partial, Failed)
  - ✅ Display filename and import date
  - ✅ Show record counts (Total, Successful, Failed)
  - ✅ Retry button for partial/failed imports
  - ✅ View error details modal
  - ✅ Pagination controls

## 3. End-to-End Workflow Testing

### Workflow 1: Simple CSV Import (Happy Path)
**Steps**:
1. User navigates to Data → Bulk Import
2. Selects CSV file with 50 leads
3. Clicks Import
4. API processes file and creates 50 leads
5. Success message shows "50 of 50 imported"
6. Import history updated with entry
7. Leads appear in Lead List view

**Verification**:
- ✅ Database contains 50 new leads
- ✅ Import log has TotalRecords=50, SuccessfulRecords=50, FailedRecords=0
- ✅ All leads have correct OwnerId and CreatedBy
- ✅ Email addresses are unique (if constraint exists)

### Workflow 2: Partial Import (Some Failures)
**Steps**:
1. User uploads CSV with 100 leads
2. 5 rows have invalid data (missing name)
3. 95 rows are valid

**Verification**:
- ✅ 95 leads created successfully
- ✅ Import status is "Partial"
- ✅ Error log captures 5 failures with row numbers
- ✅ User can see error details in UI
- ✅ Failed rows are NOT created in database

### Workflow 3: Import with Column Mapping
**Steps**:
1. CSV uses non-standard headers: "GivenName", "Surname", "ContactEmail"
2. User selects column mapping profile
3. System maps: GivenName→FirstName, Surname→LastName, ContactEmail→Email
4. Import succeeds with correct mapping

**Verification**:
- ✅ FirstName populated from GivenName column
- ✅ LastName populated from Surname column
- ✅ Email populated from ContactEmail column

## 4. Multi-Tenancy Testing

### Test Case: Agency Isolation
- **Scenario**: Two users from different agencies import leads
  - Agency A User imports 50 leads
  - Agency B User imports 30 leads

**Verification**:
- ✅ Agency A sees 50 imports in history (not 30)
- ✅ Agency B sees 30 imports in history (not 50)
- ✅ Leads filtered by AgencyId
- ✅ Users cannot access other agency imports

## 5. Error Handling Testing

### Test Cases
- ❌ Database connection lost during import → Graceful error message
- ❌ Disk space full during file write → User notification
- ❌ Concurrent imports from same user → Handle second request appropriately
- ❌ Invalid characters in CSV → Sanitize or skip row
- ❌ Very large files (1GB+) → Timeout or stream processing
- ❌ Special characters in names (é, ñ, 中文) → Preserve encoding

## 6. Performance Testing

### Benchmarks
| Scenario | Expected Duration | Target |
|----------|-------------------|--------|
| 100 leads | < 2 seconds | Pass |
| 1,000 leads | < 10 seconds | Pass |
| 10,000 leads | < 60 seconds | Pass |
| 100,000 leads | < 5 minutes | Consider async |

### Resource Monitoring
- Memory usage during large import
- Database query efficiency
- API response times under load

## 7. Security Testing

### Test Cases
- ✅ User cannot import into other user's agency
- ✅ Unauthenticated requests return 401
- ✅ Invalid JWT token rejected
- ✅ File upload doesn't allow path traversal attacks
- ✅ CSV injection prevention (formula injection)
- ✅ SQL injection prevention in data fields
- ✅ Rate limiting on bulk operations (if enforced)

## 8. Data Validation Testing

### CSV Data Validation
- ✅ Email format validation
- ✅ Phone number format (if required)
- ✅ Required fields checking
- ✅ Max length validation for strings
- ✅ Datetime format parsing (if dates imported)
- ✅ Numeric field type checking

## 9. Database Constraint Testing

### Foreign Key Constraints
- ✅ OwnerId must be valid User ID
- ✅ StatusId must be valid Status ID
- ✅ CompanyId (if provided) must be valid Company ID
- ✅ SourceId (if provided) must be valid Lookup ID
- ✅ AgencyId must be valid Agency ID

## 10. Regression Testing

### Existing Functionality
- ✅ Manual lead creation still works
- ✅ Lead editing not affected by import
- ✅ Lead deletion not affected by import
- ✅ Search/filter still works with imported leads
- ✅ Reports include imported leads
- ✅ User permissions not affected

## Test Execution Plan

### Phase 1: Backend Unit Tests (Optional)
- Write xUnit tests for ImportService
- Mock DbContext for data layer testing
- Test individual methods in isolation

### Phase 2: Integration Tests
- Set up test database with seeded data
- Execute API tests against real database
- Verify complete workflows

### Phase 3: Frontend Testing
- Unit tests for Angular components
- E2E tests with Cypress/Playwright
- Manual testing in browser

### Phase 4: User Acceptance Testing (UAT)
- Real users test with actual data
- Gather feedback on UX
- Verify business requirements met

## Success Criteria

✅ All test cases passing
✅ Zero data loss during import
✅ Performance meets benchmarks
✅ Error messages clear and helpful
✅ Multi-tenancy properly isolated
✅ Security vulnerabilities mitigated
✅ No regression in existing features

## Known Limitations

⚠️ Column mapping limited to CSV profiles
⚠️ No automatic company/source lookup by name
⚠️ Import runs synchronously (no background job yet)
⚠️ No import preview before committing
⚠️ No ability to update existing leads (insert only)

## Future Enhancements

📋 Async background import job
📋 Import preview with data validation
📋 Automatic company/source creation if missing
📋 Support for .xlsx, .xls formats
📋 Duplicate detection and merge options
📋 Scheduled recurring imports
📋 Bulk edit after import
📋 Export import results as report
