# learning journal

## day 1 - level 1

since i mostly worked with node and javascript before, c# felt very strict at first. today i learned how a .net web api works in Program.cs. basically there are two parts, first you register services like controllers and swagger in builder.Services, and then after builder.Build() you set up the pipeline for incoming requests. i also learned how CreatedAtAction automatically sends a 201 status with the Location header so we dont have to return it manually.

the hardest error today was setting up swagger. my laptop has .net 10 installed instead of .net 8, and the template already came with Microsoft.AspNetCore.OpenApi instead of swagger ui. when i installed Swashbuckle.AspNetCore it gave a NU1107 version conflict error because both packages wanted different versions of Microsoft.OpenApi. took me a bit to read the error properly and realize they were clashing, so i removed Microsoft.AspNetCore.OpenApi using dotnet remove package and wired UseSwaggerUI() manually.

i used the official microsoft learn docs for asp.net core web api (https://learn.microsoft.com/en-us/aspnet/core/web-api/) and the swashbuckle getting started guide (https://learn.microsoft.com/en-us/aspnet/core/tutorials/getting-started-with-swashbuckle), plus dotnet cli help commands. the controller docs helped the most for checking which return types give 204 vs 400 vs 404.

if i started today again, i would check which dotnet sdk version is installed first before running template commands. when -f net8.0 failed, i didnt notice cd LibraryApi also failed and accidentially ran git init in the parent folder, so i had to delete .git and clean it up.

right now everything is stored in a static list in memory with lock, so all books disappear when i restart the server. still a bit unsure how asp.net core manages service lifetimes like AddScoped vs AddSingleton once we hook up a real database tomorrow.


## day 2 and 3 - level 2

today i moved away from the in-memory list to a real sqlite database using ef core, and split the project properly into controllers, services, and dtos instead of putting everything in one file. learned why we shouldnt return database entities directly from controllers — using separate create, update, and response dtos stops users from sending fake ids on post requests, and data annotations like [Required] and [EmailAddress] automatically return 400 errors. also understood how constructor dependency injection works with AddScoped so each http request gets its own AppDbContext instance.

i hit two silly package issues while setting up ef core. first i ran dotnet add package while still sitting in the parent folder instead of inside LibraryApi, so dotnet build kept saying EntityFrameworkCore does not exist. second, once i cd'd into the right folder, nuget tried installing ef core 11.0.0 which just came out for .net 11 and threw a NU1202 compatibility error against my net10.0 project. fixed it by pinning the version with -v 10.0.* and then ran dotnet ef migrations add InitialCreate.

i used the microsoft learn ef core sqlite getting started docs (https://learn.microsoft.com/en-us/ef/core/get-started/overview/first-app) and the asp.net core dependency injection docs (https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection). the ef core guide helped the most for setting up AppDbContext and unique indexes in OnModelCreating.

if i started this level again, i would double check my terminal directory before running dotnet add package commands and pin package versions upfront when using a newer sdk.

having both an interface (IBookService) and a class (BookService) for every service still feels like extra boilerplate right now, though i know it helps for mocking in tests later. also still unsure how ef core handles race conditions if two users try borrowing the last copy of a book at the exact same time.


## day 4 - level 3

today i built the loan borrow and return logic, added query filtering and pagination on GET /api/books, and wired up global exception handling and logging. learned why wrapping borrow and return inside BeginTransactionAsync is important — if creating a loan record succeeds but updating AvailableCopies fails midway, the transaction rolls everything back so copy counts never go out of sync. also saw how IQueryable chains Where filters before ef core turns it into sql with Skip and Take, and how IExceptionHandler returns clean ProblemDetails json instead of leaking stack traces.

the hardest error was a couple of compiler errors while refactoring existing files for level 3. first i accidentially deleted DeleteAsync when updating GetAllAsync in BookService, which threw CS0535 because BookService no longer matched IBookService. right after that i added the GET /api/members/{id}/loans endpoint in MembersController before injecting ILoanService into its constructor, giving CS0103. running dotnet build showed the exact line numbers and fixed both quickly.

i used the microsoft learn ef core transactions docs (https://learn.microsoft.com/en-us/ef/core/saving/transactions) and the asp.net core error handling docs for IExceptionHandler (https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling). the transactions guide helped the most for keeping loan creation and stock updates atomic.

if i started today again, i would update interfaces and constructor dependencies first before writing new controller routes so i dont hit partial build errors.

still a bit unsure about how sqlite handles write locks under heavy concurrent requests compared to postgres, and how to cleanly mock AppDbContext if i write unit tests in level 4.