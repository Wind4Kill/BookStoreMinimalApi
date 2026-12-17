using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BookStoreMinimalApi.Domain.Exceptions;

namespace BookStoreMinimalApi.Application.Exceptions
{
    public class EntityNotFoundException : BaseException
    {
        public EntityNotFoundException(string message, object? scope):base(message, scope){}

        public EntityNotFoundException(string message, Exception? inner, object? scope) : base(message, inner, scope) { }
    }
}