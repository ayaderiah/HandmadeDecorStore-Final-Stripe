using CustomerManagement.Data;
using CustomerManagement.Models;
using Microsoft.EntityFrameworkCore;
using Stripe.Checkout;

namespace CustomerManagement.Services
{
    public class CartService
    {
        private readonly CustomerDbContext _context;

        public CartService(CustomerDbContext context)
        {
            _context = context;
        }

        // جلب السلة النشطة أو إنشاء سلة جديدة
        public async Task<Cart> GetOrCreateCartAsync(string? sessionId = "default-user")
        {
            var cart = await _context.Carts
                .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.SessionId == sessionId && !c.IsCheckedOut);

            if (cart == null)
            {
                cart = new Cart { SessionId = sessionId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            return cart;
        }

        // إضافة منتج إلى السلة
        public async Task AddToCartAsync(Product product, int quantity = 1, string? sessionId = "default-user")
        {
            var cart = await GetOrCreateCartAsync(sessionId);
            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == product.Id);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.Id,
                    Quantity = quantity,
                    UnitPrice = product.Price,
                    DiscountAmount = product.DiscountAmount
                });
            }

            cart.UpdatedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // حذف منتج من السلة
        public async Task RemoveFromCartAsync(int cartItemId)
        {
            var item = await _context.CartItems.FindAsync(cartItemId);
            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
            }
        }

        // إتمام عملية الشراء وتفريغ السلة
        public async Task CheckoutAsync(int cartId)
        {
            var cart = await _context.Carts.FindAsync(cartId);
            if (cart != null)
            {
                cart.IsCheckedOut = true;
                cart.UpdatedOn = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        // إنشاء جلسة الدفع عبر Stripe Checkout
        public async Task<string> CreateStripeCheckoutSessionAsync(Cart cart, string baseUrl)
        {
            var lineItems = new List<SessionLineItemOptions>();

            foreach (var item in cart.Items)
            {
                lineItems.Add(new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "usd",
                        UnitAmount = (long)(item.FinalUnitPrice * 100),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Product?.NameEn ?? "Handmade Product"
                        }
                    },
                    Quantity = item.Quantity
                });
            }

            var options = new SessionCreateOptions
            {
                LineItems = lineItems,
                Mode = "payment",
                SuccessUrl = $"{baseUrl}cart?success=true&cartId={cart.Id}",
                CancelUrl = $"{baseUrl}cart?canceled=true"
            };

            var service = new SessionService();
            Session session = await service.CreateAsync(options);
            return session.Url;
        }
    }
}
