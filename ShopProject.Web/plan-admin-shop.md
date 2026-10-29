# پیاده‌سازی و بهبود ویژگی‌های Admin و Shop

## Understanding
کاربر می‌خواهد تعدادی ویژگی را اضافه، بهبود یا اصلاح کند:
1. Lazy loading برای عکس‌ها
2. Paging پنهان از Google (robots.txt)
3. Paging در admin panel (وجود ندارد)
4. رنگ‌بندی دکمه Edit
5. آیکون‌های Edit/Delete
6. Dialog‌های Modal (Edit 80%, Delete 80%)

## Assumptions
- Lazy loading برای تصاویر جزئی پیاده‌سازی شده است (loading="lazy" در Admin Products)
- Admin panel فعلاً پaging ندارد (همه محصولات یک صفحه)
- Modal handlers برای Edit/Delete وجود دارند اما ممکن است نیاز به بهبود داشته باشند
- Google robots.txt وجود ندارد یا متناسب کانفیگ نشده است

## Approach
**مرحله 1: Lazy Loading**
- بررسی تمام تصاویر در کل پروژه (Admin + Frontend)
- اضافه کردن `loading="lazy"` به تمام عکس‌های پویا

**مرحله 2: Paging مخفی از Google**
- ایجاد `/wwwroot/robots.txt` برای پنهان کردن صفحات paging از Google
- اضافه کردن meta tag `robots` به Razor layouts

**مرحله 3: Admin Panel Paging**
- تعدیل `ProductsController` برای اضافه کردن pagination
- تعدیل `CategoriesController` برای pagination
- تعدیل model و views برای نمایش pagination

**مرحله 4: Edit Button Color و Icons**
- اصلاح CSS برای دکمه‌های Edit/Delete
- اطمینان از اینکه آیکون‌ها به درستی نمایش داده می‌شوند

**مرحله 5: Modal Dialogs (80% Width)**
- بررسی و بهبود admin-modal.js
- تنظیم عرض modal‌ها به 80%
- اطمینان از Edit/Delete modal صحیح کار می‌کنند

## Key Files
- ShopProject.Web/Areas/Admin/Controllers/ProductsController.cs - نیاز به pagination
- ShopProject.Web/Areas/Admin/Views/Products/Index.cshtml - نمایش pagination
- ShopProject.Web/wwwroot/js/admin-modal.js - بهبود modal handling
- ShopProject.Web/wwwroot/css/admin.css - styling دکمه‌ها و modal
- ShopProject.Web/Views/Products/Index.cshtml - lazy loading برای فرانت‌اند
- ShopProject.Web/wwwroot/robots.txt - NOT EXISTS, needs creation

## Risks & Open Questions
- آیا Pagination باید برای تمام admin controllers اعمال شود یا فقط Products؟
- حداکثر تعداد سطرها در هر صفحه چقدر باشد؟
- آیا frontend products page نیاز به pagination دارد؟

## Steps
1. Add lazy loading to all product images in admin index view
2. Add lazy loading to frontend shop page images
3. Create robots.txt file for hiding pagination from search engines
4. Add pagination to ProductsController index action
5. Update ProductListViewModel with pagination properties
6. Update admin products index view to display pagination controls
7. Add pagination to CategoriesController
8. Update admin categories index view
9. Fix/improve admin modal styling to 80% width
10. Ensure edit and delete button icons are properly styled
11. Test all changes and verify no compilation errors
