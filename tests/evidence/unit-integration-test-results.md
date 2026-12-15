# Unit & Integration Test Execution Results — Group 05 (SSI-02)

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Date:** 2026-12-15 (UTC)
- **Branch:** `feat/complete-ssi02`
- **Runtime:** Docker `mcr.microsoft.com/dotnet/sdk:10.0` (.NET 10.0.16, xUnit.net VSTest Adapter v2.8.2)
- **Command Executed:**
  ```bash
  docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
    dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release --logger "console;verbosity=normal"
  ```

---

## 1. Execution Summary

| Metric | Value |
|---|---|
| **Result** | **Test Run Successful** |
| **Total Tests** | **45** |
| **Passed** | **45** |
| **Failed** | **0** |
| **Skipped** | **0** |
| **Duration** | **6.4225 Seconds** |

---

## 2. Test Suite Breakdown

| Test Class | Count | Scope Covered |
|---|---:|---|
| `ApiIntegrationTests` | 11 | Health endpoints, JWT secret validation, Dual login contract, `OnTokenValidated` deactivation/role revocation (`401`), Reports & XML RBAC, XML HTTP camelCase errors/XXE/conflict/no-BOM export, `/api/*` prefix & CORS |
| `CirculationAndBusinessRulesTests` *(new)* | 6 | Register auto-`Standard` membership + immediate borrow, Admin `PUT /api/users/{id}/role` & `/status` + self-demotion/self-lockout `409`, Exact borrow quota limit (`limit` vs `limit+1`) & unpaid penalty block, Renewal max limit / overdue block / reservation block + `LoanStatusHistory`, FIFO reservation lifecycle (return -> `ON_HOLD` -> cancel promotes next -> cancel frees `AVAILABLE`), Overdue return penalty calculation + exact due-date `0` penalty + `ACTIVE -> OVERDUE -> RETURNED` history + `/pay` + `/waive` |
| `RbacBoundaryAndConcurrencyTests` *(new)* | 5 | 4-role RBAC matrix & `READER` cross-reader ownership isolation (`403`), Boundary validation (invalid/bad-checksum ISBN, weak password, waive reason `0`/`256`/`255` chars, inverted report dates), Concurrency parallel borrow same copy (`1 x 201`, `1 x 409`) + `ON_LOAN` status override guard (`409`), Concurrency parallel borrow at remaining quota `1` (`1 x 201`, `1 x 409`), Concurrency parallel double-pay same penalty (`1 x 201`, `1 x 409`, 1 `Payment`) |
| `ReportServiceTests` | 7 | All 7 SSI-02 KPIs/metrics, all 6 drill-down dimensions, `fromDate > toDate` `400`, `MaxReportRows` bounds, CSV formula injection neutralization & no-BOM UTF-8, JSON & XML export |
| `XmlCatalogServiceTests` | 16 | Copy status XML↔DB round-trip (6 statuses), XSD byte-identity check, valid/invalid/empty XSD validation, invalid copy code XSD rejection, XXE/DTD rejection, duplicate copy code `409` rollback (0 partial writes), UTF-8 no-BOM export round-trip |
| **Total** | **45** | **100% Passed (0 Failed, 0 Skipped)** |

---

## 3. Exact Observed Test Output

```text
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Lost", dbStatus: LOST) [16 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Reserved", dbStatus: ON_HOLD) [< 1 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Loaned", dbStatus: ON_LOAN) [< 1 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Available", dbStatus: AVAILABLE) [< 1 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Damaged", dbStatus: DAMAGED) [< 1 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.CopyStatusMapping_RoundTripsBetweenXmlAndDb(xmlStatus: "Inactive", dbStatus: WITHDRAWN) [< 1 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.AllReportMethods_Throw400BadRequest_WhenFromDateIsAfterToDate [93 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_ExistingDbCopyCode_Throws409ConflictWithoutAddingNewRecords [664 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_DuplicateBatchCopyCode_Throws409ConflictWithoutPersisting [76 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.W3cXsdValidation_SamplesAndEmptyCatalog_ProduceExpectedResults [25 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.XsdSchemas_RootAndBackendCopy_AreByteIdentical [1 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportAndExportCatalogAsync_ValidSample_RoundTripsCleanlyWithUtf8NoBom [193 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_RejectsInvalidCopyCodePatternAtXsdValidation(badCopyCode: "ABC") [16 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_RejectsInvalidCopyCodePatternAtXsdValidation(badCopyCode: "COPY_01") [10 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ExportCatalogAsync_EmptyDatabase_EmitsUtf8NoBomValidXmlAndReimportsCleanly [11 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.ExportReportAsync_Csv_NeutralizesAllFormulaTriggersAndOmitsUtf8Bom [951 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_InvalidSchemaSample_ThrowsValidationExceptionWithZeroDbWrites [19 ms]
  Passed LibraryManagement.Tests.XmlCatalogServiceTests.ImportCatalogAsync_RejectsDtdAndXxePayload_WithZeroDbWrites [7 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.ExportReportAsync_JsonAndXml_ProduceValidPayloadsWithoutBom [124 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.DrillDownAndExport_EnforceMaxRowsBounds [54 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.GetDrillDownAsync_AllSixDimensions_FilterProperlyAndMatchTv3LoanDtoShape [211 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.GetPopularTitlesAndInactiveItems_ReturnAccurateRankingsAndFilters [40 ms]
  Passed LibraryManagement.Tests.ReportServiceTests.GetDashboardAsync_ComputesAllKpisMonthlyVolumeAndCategorySummaries [200 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.HealthEndpoints_Return200Healthy [3 s]
  Passed LibraryManagement.Tests.ApiIntegrationTests.Login_ReturnsDualTokenAndUserContractFields_IncludingReaderId [121 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtTokenService_ResolveSecret_RejectsMissingShortOrPlaceholderSecrets(secretValue: "ReplaceWithAStrongAtLeast32CharSecret!") [< 1 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtTokenService_ResolveSecret_RejectsMissingShortOrPlaceholderSecrets(secretValue: "") [< 1 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtTokenService_ResolveSecret_RejectsMissingShortOrPlaceholderSecrets(secretValue: null) [< 1 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtTokenService_ResolveSecret_RejectsMissingShortOrPlaceholderSecrets(secretValue: "too-short-secret") [< 1 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtBearerOnTokenValidated_RejectsDeactivatedUserAndRoleChangesWith401 [173 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.Register_AutoCreatesActiveStandardMembership_AndReaderCanBorrowImmediately [3 s]
  Passed LibraryManagement.Tests.RbacBoundaryAndConcurrencyTests.Concurrency_ParallelBorrowAtRemainingQuotaOne_NeverExceedsMaxActiveLoans [3 s]
  Passed LibraryManagement.Tests.ApiIntegrationTests.ReportsAndXmlEndpoints_EnforceRbacAcrossRoles [281 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.JwtTokenService_ResolveSecret_AcceptsValidConfiguredOrEnvSecret [< 1 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.Tv1Controllers_ExposeApiPrefix_AndCorsAllowsConfiguredOrigin [227 ms]
  Passed LibraryManagement.Tests.ApiIntegrationTests.XmlCatalogHttpEndpoints_ValidateErrorsCamelCaseRejectXxeHandleConflictAndExportNoBom [202 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.OverdueReturn_CreatesPenaltyAndHistory_ExactDueDateCreatesNoPenalty_PayAndWaiveWork [760 ms]
  Passed LibraryManagement.Tests.RbacBoundaryAndConcurrencyTests.RbacAndOwnership_ReaderCannotAccessOtherReadersResources_AndRoleMatrixEnforced [780 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.CreateLoan_EnforcesExactBorrowLimit_AndBlocksUnpaidPenaltiesAtThreshold [358 ms]
  Passed LibraryManagement.Tests.RbacBoundaryAndConcurrencyTests.BoundaryValidation_InvalidIsbnWeakPasswordWaiveReasonAndInvertedReportDatesReturn400 [370 ms]
  Passed LibraryManagement.Tests.RbacBoundaryAndConcurrencyTests.Concurrency_ParallelDoublePaySamePenalty_OnlyOnePaymentSucceeds [232 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.RenewLoan_EnforcesMaxLimit_OverdueBlock_AndReservationBlock_WithStatusHistory [438 ms]
  Passed LibraryManagement.Tests.RbacBoundaryAndConcurrencyTests.Concurrency_ParallelBorrowSameCopy_OnlyOneSucceeds_AndCopyStatusRemainsConsistent [399 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.AdminUserEndpoints_UpdateRoleAndStatus_AndBlockSelfDemotionOrLockout [252 ms]
  Passed LibraryManagement.Tests.CirculationAndBusinessRulesTests.ReservationFifoLifecycle_ReturnHoldsForFirst_CancelPromotesNextThenFreesCopy [534 ms]

Test Run Successful.
Total tests: 45
     Passed: 45
 Total time: 6.4225 Seconds
```
