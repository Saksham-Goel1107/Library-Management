# learning journal

## day 1 - level 1

since i mostly worked with node and javascript before, c# felt pretty strict at first. today i figured out how Program.cs actually runs a .net web api. basically it splits into two parts: first you register things like controllers and swagger in builder.Services, and after builder.Build() you set up the request pipeline. also saw that CreatedAtAction automatically sends back a 201 with the Location header so we dont have to build it manually.

biggest headache today was getting swagger to work. i have .net 10 installed on my laptop instead of .net 8, and the default template comes with Microsoft.AspNetCore.OpenApi instead of swagger ui. when i added Swashbuckle.AspNetCore it threw a NU1107 version conflict because both packages wanted different versions of Microsoft.OpenApi. took me a bit to read the error properly and realize they were clashing, so i just removed Microsoft.AspNetCore.OpenApi and wired UseSwaggerUI() myself. also when -f net8.0 failed earlier i didnt notice cd LibraryApi failed too and accidentially ran git init in the parent folder, had to delete .git and clean it up.

mostly used the microsoft learn web api docs (https://learn.microsoft.com/en-us/aspnet/core/web-api/) and swashbuckle setup guide (https://learn.microsoft.com/en-us/aspnet/core/tutorials/getting-started-with-swashbuckle). right now everything is in a static list with lock so all books wipe out when i stop the server, still not totally clear on how AddScoped and AddSingleton work once we add a real database.


## day 2 & 3 - level 2

moved away from the in-memory list to sqlite with ef core today and split the project into controllers, services, and dtos. at first having separate create, update, and response dtos plus an interface for every service felt like extra boilerplate compared to express, but it makes sense now — dtos stop users from sending fake ids on post requests, and attributes like [Required] and [EmailAddress] handle 400 validation automatically before the controller even runs.

ran into two dumb package issues while setting up ef core:
- ran dotnet add package while still sitting in the parent folder instead of inside LibraryApi, so dotnet build kept saying EntityFrameworkCore does not exist
- once i cd'd into the right folder, nuget tried pulling ef core 11.0.0 (which just came out for .net 11) and gave a NU1202 error against my net10.0 project. pinned it with -v 10.0.* and then ran dotnet ef migrations add InitialCreate.

followed the ef core sqlite getting started guide (https://learn.microsoft.com/en-us/ef/core/get-started/overview/first-app) and the dependency injection docs (https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection). if i did this again i would check my terminal path and lock package versions upfront. still wondering how ef core handles race conditions if two people try borrowing the last copy of a book at the exact same time.


## day 4 - level 3

built the loan borrow/return rules, book filtering + pagination, and global error handling today. wrapping borrow and return inside BeginTransactionAsync was the main thing i picked up — if creating the loan works but updating AvailableCopies fails, the transaction rolls both back so stock numbers dont get messed up. also used IQueryable to chain Where filters before Skip and Take hit sqlite, and set up IExceptionHandler so crashes return clean ProblemDetails json instead of stack traces.

got tripped up by two compiler errors while refactoring old files. when i updated GetAllAsync in BookService for pagination i accidentially deleted DeleteAsync, which threw CS0535 because it no longer matched IBookService. right after that i added the /members/{id}/loans route in MembersController before injecting ILoanService in the constructor, giving CS0103. checked the microsoft docs on ef core transactions and error handling while wiring this up, definitely going to update interfaces and constructors first next time before touching controllers.


## day 5 - level 4

finished the two stretch goals today: the GET /api/loans/overdue report endpoint and 9 unit tests for LoanService using xunit and moq. learned the arrange-act-assert pattern, mocking ILogger with Moq, and giving each test its own in-memory database using Guid.NewGuid() so tests dont pollute each other's data.

hit a weird issue when running the tests because ef core's in-memory database doesnt support real transactions, so BeginTransactionAsync in LoanService threw a warning/error. fixed it by ignoring InMemoryEventId.TransactionIgnoredWarning in DbContextOptionsBuilder (and remembered to pin Microsoft.EntityFrameworkCore.InMemory to 10.0.* this time). used the xunit cli docs (https://xunit.net/docs/getting-started/netcore/cmdline) and ef core testing docs (https://learn.microsoft.com/en-us/ef/core/testing/). would still like to try WebApplicationFactory later to test full http requests end to end instead of just calling service methods directly.