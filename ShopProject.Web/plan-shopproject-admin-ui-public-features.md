# 🎯 ShopProject - Admin UI و Public Features بهسازی

## Understanding
شما می‌خواهید بهبودهای زیر را پیاده‌سازی کنید:
1. **Lazy Loading** - بارگذاری تصاویر تنبل (lazy)
2. **SEO Pagination** - پنهان کردن pagination برای گوگل (rel="nofollow")
3. **Admin Panel Edit/Delete** - دیالوگ‌های مدال 80% عرض
4. **Button Styling** - رنگ و آیکون‌های مناسب برای دکمه‌های edit و delete
5. **Admin Panel** - بدون pagination (موجود)

## Assumptions
- Lazy loading در بخش عمومی (Public) برای تصاویر products
- Admin panel فعلاً pagination ندارد - نیازی نیست
- Edit/Delete در Admin Products: دیالوگ 80% عرض در همان صفحه
- استفاده از Bootstrap یا custom CSS برای دیالوگ‌ها
- Icons: استفاده از SVG یا emojis ساده

## Approach
تمام رد‌تغییرات به مرحله‌ای انجام خواهد شد:

1. **Admin Buttons** - رنگ و آیکون Editor و Delete buttons در `/Admin/Views/Products/Index.cshtml`
2. **Admin Modal JavaScript** - ایجاد دیالوگ‌های 80% عرض برای Edit/Delete
3. **Admin CSS Modal** - استایل‌های مدال دیالوگ
4. **Public Lazy Loading** - اضافه کردن lazy loading به تصاویر
5. **SEO Pagination** - اضافه کردن rel="nofollow" به pagination links

## Key Files
- `ShopProject.Web/Areas/Admin/Views/Products/Index.cshtml` - دکمه‌های edit/delete
- `ShopProject.Web/wwwroot/js/admin-products.js` - JavaScript برای دیالوگ‌ها
- `ShopProject.Web/wwwroot/css/admin.css` - Styling برای مدال‌ها
- `ShopProject.Web/Views/Products/Index.cshtml` - Pagination SEO
- `ShopProject.Web/Views/Shared/_ProductCard.cshtml` - Lazy loading images

## Risks & Open Questions
- رابط بین Edit modal و server چگونه باشد؟
- آیا از partial view استفاده کنیم یا API call؟
- Modal close event و validation handling

**Progress**: 50% [█████░░░░░]

**Last Updated**: 2026-10-27 17:36:00

## 📝 Plan Steps
- ✅ **اضافه کردن رنگ و آیکون به دکمه‌های Edit/Delete در Admin Products**
- ✅ **ایجاد CSS برای Admin Modal dialog (80% عرض)**
- ✅ **اضافه کردن JavaScript برای باز کردن Edit/Delete در modal**
- 🔄 **اضافه کردن lazy loading برای Product Card images**
-  **اضافه کردن rel="nofollow" به pagination links**
-  **تست و اصلاح‌ها**

