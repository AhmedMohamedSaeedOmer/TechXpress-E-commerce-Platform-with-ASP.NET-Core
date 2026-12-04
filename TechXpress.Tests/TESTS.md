# Automated tests: which test case of the test plan each one covers

Run all:   dotnet test
Run one:   dotnet test --filter "FullyQualifiedName~PaymentServiceTests"

Unit tests (xUnit + Moq, repositories and Stripe replaced by mocks)   -> folder Unit/
Integration tests (xUnit + SQLite in memory, real Unit of Work)       -> folder Integration/

| Test case | Covered by |
| --- | --- |
| TC-08 Search by keyword | CatalogIntegrationTests.Search_ByKeyword_ReturnsOnlyMatchingProducts |
| TC-09 Category filter | CatalogIntegrationTests.Search_ByCategory_ReturnsOnlyProductsOfThatCategory (price range: by hand) |
| TC-11 Search with no result | CatalogIntegrationTests.Search_NonsenseWord_ReturnsAnEmptyList |
| TC-13 Same product twice | CartServiceTests.AddItem_SameProductTwice_KeepsOneLineWithQuantityTwo |
| TC-14 Remove a product | CartServiceTests.RemoveItem_RemovesTheLineAndTotalsUpdate |
| TC-15 Cart survives navigation | CartServiceTests.Cart_SurvivesNavigation_AnotherServiceInstanceSeesTheSameItems |
| TC-16 Totals calculation | CartServiceTests.CalculateTotals_* (including the discount rule) |
| TC-17 Out-of-stock product | CartServiceTests.AddItem_OutOfStockProduct_FailsAndAddsNothing |
| TC-19 Place an order | OrderPlacementTests.PlaceOrder_CreatesAPendingOrder_AndReducesTheStock |
| TC-20 Transaction is atomic | OrderPlacementTests.PlaceOrder_SecondItemWithoutStock_SavesNothing, PlaceOrder_WhenTheSaveFails_RollsBackTheOrderAndTheStockChange |
| TC-21 Quantity above stock | OrderPlacementTests.PlaceOrder_QuantityAboveStock_FailsAndCreatesNoOrder |
| TC-22 Order history | OrderPlacementTests.Orders_EachCustomerOnlySeesTheirOwn |
| TC-23 Another user's order | OrderPlacementTests.Orders_EachCustomerOnlySeesTheirOwn (service returns null, the controller turns it into 404) |
| TC-26 Cancel restores stock | OrderServiceTests.Cancel_*, OrderPlacementTests.CancelOrder_PutsTheStockBackAndMarksTheOrderCancelled |
| TC-27 Amount check | PaymentServiceTests.Create_WithoutDiscount_*, Create_WithDiscount_*, Confirm_PaidAmountDifferentFromOrderTotal_Fails |
| TC-28 Refresh the success page | PaymentServiceTests.Confirm_OrderAlreadyPaid_*, Confirm_PaymentAlreadyRecorded_* |
| TC-29 Payment service with a mock | PaymentServiceTests.Confirm_PaidSession_*, Confirm_SessionThatIsNotPaid_*, Confirm_WhenStripeThrows_* |
| TC-35 Delete a product | ProductServiceTests.Delete_*, CatalogIntegrationTests.DeleteProduct_* |
| TC-36 Delete a category with products | CategoryServiceTests.Delete_*, CatalogIntegrationTests.DeleteCategory_WithProducts_* |
| TC-38 Update an order status | OrderServiceTests.UpdateStatus_*, OrderStatusRulesTests |
| TC-43 SQL injection text | CatalogIntegrationTests.Search_SqlInjectionText_ReturnsNothingAndDoesNotFail |
| TC-44 Price tampering | OrderPlacementTests.PlaceOrder_IgnoresThePriceSentByTheBrowser |

Not automated (done by hand in the browser): TC-01 to TC-07, TC-10, TC-12, TC-18, TC-24, TC-25,
TC-30 to TC-34, TC-37, TC-39 to TC-42, TC-45 to TC-48.
