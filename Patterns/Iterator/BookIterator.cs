using BookStoreApp.Models;

namespace BookStoreApp.Patterns.Iterator
{
    /// <summary>
    /// ITERATOR PATTERN
    /// Mục đích: Cung cấp cách truy cập tuần tự các phần tử của collection
    ///           mà không cần biết cấu trúc nội bộ của nó.
    /// Ứng dụng: Duyệt giỏ hàng, lọc/hiển thị sách theo điều kiện.
    /// </summary>

    // Iterator interface
    public interface IBookIterator
    {
        bool HasNext();
        Book Next();
        void Reset();
    }

    // Concrete Iterator: duyệt theo giá tăng dần
    public class PriceSortedIterator : IBookIterator
    {
        private readonly List<Book> _sortedBooks;
        private int _position = 0;

        public PriceSortedIterator(IEnumerable<Book> books)
        {
            // Sắp xếp theo giá tăng dần khi khởi tạo
            _sortedBooks = books.OrderBy(b => b.Price).ToList();
        }

        public bool HasNext() => _position < _sortedBooks.Count;

        public Book Next() => _sortedBooks[_position++];

        public void Reset() => _position = 0;
    }

    // Concrete Iterator: duyệt chỉ sách còn hàng
    public class InStockIterator : IBookIterator
    {
        private readonly List<Book> _inStockBooks;
        private int _position = 0;

        public InStockIterator(IEnumerable<Book> books)
        {
            _inStockBooks = books.Where(b => b.Stock > 0).ToList();
        }

        public bool HasNext() => _position < _inStockBooks.Count;

        public Book Next() => _inStockBooks[_position++];

        public void Reset() => _position = 0;
    }

    // Aggregate interface — collection có thể tạo iterator
    public interface IBookCollection
    {
        IBookIterator CreatePriceSortedIterator();
        IBookIterator CreateInStockIterator();
    }

    // Concrete Aggregate
    public class BookCollection : IBookCollection
    {
        private readonly List<Book> _books;

        public BookCollection(IEnumerable<Book> books)
        {
            _books = books.ToList();
        }

        public IBookIterator CreatePriceSortedIterator()
            => new PriceSortedIterator(_books);

        public IBookIterator CreateInStockIterator()
            => new InStockIterator(_books);
    }
}