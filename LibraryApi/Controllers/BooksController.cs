using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private static readonly List<Book> _books = new()
    {
        new Book
        {
            Id = 1,
            Title = "Clean Architecture",
            Author = "Robert C. Martin",
            ISBN = "978-0134494166",
            PublishedYear = 2017,
            TotalCopies = 5,
            AvailableCopies = 5
        }
    };

    private static int _nextId = 2;
    private static readonly object _lock = new();

    // GET: api/books
    [HttpGet]
    public ActionResult<IEnumerable<Book>> GetAll()
    {
        lock (_lock)
        {
            return Ok(_books.ToList());
        }
    }

    // GET: api/books/{id}
    [HttpGet("{id:int}")]
    public ActionResult<Book> GetById(int id)
    {
        lock (_lock)
        {
            var book = _books.FirstOrDefault(b => b.Id == id);
            if (book is null)
                return NotFound(new { message = $"Book with ID {id} was not found." });

            return Ok(book);
        }
    }

    // POST: api/books
    [HttpPost]
    public ActionResult<Book> Create([FromBody] Book newBook)
    {
        if (string.IsNullOrWhiteSpace(newBook.Title) ||
            string.IsNullOrWhiteSpace(newBook.Author) ||
            string.IsNullOrWhiteSpace(newBook.ISBN))
        {
            return BadRequest(new { message = "Title, Author, and ISBN are required." });
        }

        if (newBook.TotalCopies < 0 || newBook.AvailableCopies < 0 || newBook.AvailableCopies > newBook.TotalCopies)
        {
            return BadRequest(new { message = "Invalid copy counts. AvailableCopies must be between 0 and TotalCopies." });
        }

        lock (_lock)
        {
            if (_books.Any(b => b.ISBN.Equals(newBook.ISBN, StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(new { message = $"A book with ISBN '{newBook.ISBN}' already exists." });
            }

            newBook.Id = _nextId++;
            _books.Add(newBook);

            return CreatedAtAction(nameof(GetById), new { id = newBook.Id }, newBook);
        }
    }

    // PUT: api/books/{id}
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Book updatedBook)
    {
        if (updatedBook.Id != 0 && updatedBook.Id != id)
            return BadRequest(new { message = "Route ID does not match payload ID." });

        if (string.IsNullOrWhiteSpace(updatedBook.Title) ||
            string.IsNullOrWhiteSpace(updatedBook.Author) ||
            string.IsNullOrWhiteSpace(updatedBook.ISBN))
        {
            return BadRequest(new { message = "Title, Author, and ISBN are required." });
        }

        if (updatedBook.TotalCopies < 0 || updatedBook.AvailableCopies < 0 || updatedBook.AvailableCopies > updatedBook.TotalCopies)
        {
            return BadRequest(new { message = "Invalid copy counts. AvailableCopies must be between 0 and TotalCopies." });
        }

        lock (_lock)
        {
            var existing = _books.FirstOrDefault(b => b.Id == id);
            if (existing is null)
                return NotFound(new { message = $"Book with ID {id} was not found." });

            if (_books.Any(b => b.Id != id && b.ISBN.Equals(updatedBook.ISBN, StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(new { message = $"Another book already uses ISBN '{updatedBook.ISBN}'." });
            }

            existing.Title = updatedBook.Title;
            existing.Author = updatedBook.Author;
            existing.ISBN = updatedBook.ISBN;
            existing.PublishedYear = updatedBook.PublishedYear;
            existing.TotalCopies = updatedBook.TotalCopies;
            existing.AvailableCopies = updatedBook.AvailableCopies;

            return NoContent();
        }
    }

    // DELETE: api/books/{id}
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        lock (_lock)
        {
            var book = _books.FirstOrDefault(b => b.Id == id);
            if (book is null)
                return NotFound(new { message = $"Book with ID {id} was not found." });

            _books.Remove(book);
            return NoContent();
        }
    }
}