using System.Diagnostics;
using System.Reflection;
using System.Text;
using BookStoreMinimalApi;
using BookStoreMinimalApi.Api;
using BookStoreMinimalApi.Api.Endpoints;
using BookStoreMinimalApi.Api.HelpClasses;
using BookStoreMinimalApi.Application;
using BookStoreMinimalApi.Data;
using BookStoreMinimalApi.Endpoints;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApiServices(builder.Configuration, builder.Environment);
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddData(builder.Configuration.GetConnectionString("PostgreConnectionString"));
builder.Host.UseSerilog((context, configuration) =>
{
      configuration.ReadFrom.Configuration(context.Configuration);
}
);
var app = builder.Build();

app.UseStatusCodePages();
app.UseSerilogRequestLogging();
if (app.Environment.IsProduction()||app.Environment.IsDevelopment())
{
      app.UseExceptionHandler();
      await app.UpdateDatabase();

      var forwardedHeadersOptions = new ForwardedHeadersOptions()
      {
            ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
              Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto

      };
      app.UseForwardedHeaders(forwardedHeadersOptions);
}
app.UseRouting();

if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
      app.UseSwagger();
      app.UseSwaggerUI();
      //Remove in prod
      await app.AddAdministrator();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
app.AddBookEndpoints();
app.AddUserEndpoints();

if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
      await app.SeedData();
}
app.Run();
