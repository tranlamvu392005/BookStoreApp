using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Services
{
    public class BookService : IBookService
    {
        private readonly ApplicationDbContext _db;

        public BookService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Book>> GetAllBooksAsync()
            => await _db.Books.Include(b => b.Category).ToListAsync();

        public async Task<Book?> GetBookByIdAsync(int id)
            => await _db.Books.Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id);

        public async Task<IEnumerable<Book>> SearchBooksAsync(string keyword)
            => await _db.Books
                .Include(b => b.Category)
                .Where(b => b.Title.Contains(keyword) || b.Author.Contains(keyword))
                .ToListAsync();

        public async Task<IEnumerable<Book>> GetBooksByCategoryAsync(int categoryId)
            => await _db.Books
                .Include(b => b.Category)
                .Where(b => b.CategoryId == categoryId)
                .ToListAsync();

        public async Task AddBookAsync(Book book)
        {
            _db.Books.Add(book);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateBookAsync(Book book)
        {
            _db.Books.Update(book);
            await _db.SaveChangesAsync();
        }

        public async Task DeleteBookAsync(int id)
        {
            var book = await _db.Books.FindAsync(id);
            if (book != null)
            {
                _db.Books.Remove(book);
                await _db.SaveChangesAsync();
            }
        }
    }
}