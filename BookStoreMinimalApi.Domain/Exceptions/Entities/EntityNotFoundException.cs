using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BookStoreMinimalApi.Domain.Exceptions;

namespace BookStoreMinimalApi.Application.Exceptions
{
    public class EntityNotFoundException : BaseException
    {
        public EntityNotFoundException(string message, Dictionary<string, object> scopeValues):base(message, scopeValues){}

        public EntityNotFoundException(string message, Exception? inner, Dictionary<string, object> scopeValues) : base(message, inner, scopeValues) { }
    }
}