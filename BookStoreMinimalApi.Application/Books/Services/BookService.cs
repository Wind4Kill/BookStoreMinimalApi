using BookStoreMinimalApi.Domain.DTOs.BookDTOs;
using Microsoft.Extensions.Caching.Memory;
using BookStoreMinimalApi.Application.Interfaces.Services;
using BookStoreMinimalApi.Application.Interfaces.Repositories;
using AutoMapper;
using BookStoreMinimalApi.Application.Books.DTOs.BookDTOs;
using BookStoreMinimalApi.Domain.Entities;
using BookStoreMinimalApi.Data;
using BookStoreMinimalApi.Application.Books.FiltrationEntities;
using BookStoreMinimalApi.Application.Exceptions;
using BookStoreMinimalApi.Application.Interfaces.Abstractions;
using BookStoreMinimalApi.Api.Endpoints;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Logging;
namespace BookStoreMinimalApi.Application.Books.Services
{
    public class BookService : IBookService
    {
        readonly ILogger<IBookService> _logger;
        readonly SemaphoreSlim semaphore = new(1, 1);
        readonly IUnitOfWork _unitOfWork;
        readonly IAuthorService _authorService;
        readonly IBookRepository _bookRepository;
        readonly ICategoryService _categoryService;
        readonly IMapper _mapper;
        readonly ICacheService<GetBookByIdDTO> _cache;
        public BookService(ILogger<IBookService> logger, IUnitOfWork unitOfWork,
        IBookRepository bookRepository,
        IAuthorService authorService,
        ICategoryService categoryService,
        IMapper mapper,
        ICacheService<GetBookByIdDTO> cache)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _bookRepository = bookRepository;
            _authorService = authorService;
            _categoryService = categoryService;
            _mapper = mapper;
            _cache = cache;
        }

        public async Task<GetBookByIdDTO> CreateBook(CreateBookDto bookDto, CancellationToken cancellationToken)
        {
            using (_logger.BeginScope(new Dictionary<string, object> { ["BookName"] = bookDto.Title }))
            {
                _logger.LogInformation("Book creation process started.");

                Author? checkAuthor = await _authorService.CheckExistingAuthor(bookDto.Author.Name, cancellationToken);

                var bookCategories = await _categoryService.
                CheckExistingCategories(bookDto.Categories.Select(c => c.CategoryName).ToArray(),
                cancellationToken);

                Book createdBook = new Book()
                {
                    Title = bookDto.Title,
                    Description = bookDto.Description,
                    Cost = bookDto.Cost,
                    Author = checkAuthor ?? new Author(bookDto.Author.DateOfBirth) { Name = bookDto.Author.Name },
                    Categories = bookCategories
                };

                createdBook = await _bookRepository.AddBook(createdBook);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Book {BookId} created.", createdBook.BookId);
                GetBookByIdDTO mappedBook = _mapper.Map<GetBookByIdDTO>(createdBook);
                return mappedBook;
            }
        }

        public async Task DeleteBook(int id, CancellationToken cancellationToken)
        {
            var scopeValues = new Dictionary<string, object> { ["BookId"] = id };
            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("Book deletion started.");
                Book requestedBook = await CheckIfBookExistsOrThrowException(id, cancellationToken, scopeValues);
                await _bookRepository.DeleteBook(requestedBook);
                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation("Book deletion succeed.");
                _cache.RemoveFromCache(id);
            }
        }

        public async Task<List<GetBookDTO>> GetAllBooks(Filtration filters, CancellationToken cancellationToken)
        {
            List<Book> requestedBooks = await _bookRepository.GetAllBooks(filters, cancellationToken);

            List<GetBookDTO> mappedBooks = _mapper.Map<List<GetBookDTO>>(requestedBooks).ToList();

            return mappedBooks;
        }

        public async Task<GetBookByIdDTO> GetBookById(int id, CancellationToken cancellationToken)
        {
            GetBookByIdDTO? requestedBookDto = _cache.GetFromCache(id, cancellationToken);
            if (requestedBookDto is null)
            {
                await semaphore.WaitAsync();
                try
                {
                    var scopeValues = new Dictionary<string, object> { ["BookId"] = id };
                    using (_logger.BeginScope(scopeValues))
                    {
                        _logger.LogInformation("Caching of book started.");
                        Book requestedBook = await CheckIfBookExistsOrThrowException(id, cancellationToken, scopeValues);
                        requestedBookDto = _mapper.Map<GetBookByIdDTO>(requestedBook);
                        _cache.AddToCache(requestedBookDto, requestedBook.BookId, cancellationToken);
                        _logger.LogInformation("Caching of book finished.");
                    }

                }
                finally
                {
                    semaphore.Release();
                }
            }
            return requestedBookDto;
        }

        public async Task UpdateBook(int id, ChangeBookDto changeBook, CancellationToken cancellationToken)
        {
            var scopeValues = new Dictionary<string, object> { ["BookId"] = id };
            using (_logger.BeginScope(scopeValues))
            {
                _logger.LogInformation("Book update started.");
                Book requestedBook = await CheckIfBookExistsOrThrowException(id, cancellationToken,scopeValues);

                _mapper.Map(changeBook, requestedBook);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _cache.RemoveFromCache(requestedBook.BookId);
                _logger.LogInformation("Book update finished");
            }

        }

        private async Task<Book> CheckIfBookExistsOrThrowException(int id, CancellationToken cancellationToken, Dictionary<string, object> scopeValues)
        {
            Book? requestedBook = await _bookRepository.GetBookById(id, cancellationToken);
            if (requestedBook is null)
            {
                throw new EntityNotFoundException("Book with such ID wasn't found.", scopeValues);
            }
            return requestedBook;
        }

    }
}