# Add Delete Order Functionality to Admin Panel

## Understanding
Add a delete button to the admin panel's order details page that allows admins to delete orders. When the button is clicked, the order should be deleted from the database.

## Assumptions
- The Order model uses an Id as primary key
- Related OrderItems will need to be deleted (cascade delete or manual deletion)
- We should use a POST request with anti-forgery validation for security
- Successful deletion should redirect back to the orders list with a success message

## Approach
1. Add a `Delete` action method to `OrdersController` that handles HTTP POST requests
2. The method will find the order, delete its related items, remove the order, and commit to database
3. Add a "Delete Order" button to the `Details.cshtml` view with a confirmation dialog
4. The button will post to the new Delete action

## Key Files
- ShopProject.Web/Areas/Admin/Controllers/OrdersController.cs - add Delete action
- ShopProject.Web/Areas/Admin/Views/Orders/Details.cshtml - add delete button

## Risks & Open Questions
- Need to confirm cascade delete is configured for OrderItems when deleting an Order
- Should we soft-delete or hard-delete orders?

## Steps
1. Add Delete action method to OrdersController
2. Add delete button to Details.cshtml view with JavaScript confirmation
3. Test the functionality by building the solution
