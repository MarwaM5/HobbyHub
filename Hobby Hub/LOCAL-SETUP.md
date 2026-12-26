# Run HobbyHub locally

The MVC application requires the .NET 10 SDK and SQL Server. Open `Hobby Hub.slnx` in Visual Studio with ASP.NET and web development installed. Run the commands below from the folder containing the solution.

1. Right-click the **Hobby Hub** web project, select **Manage User Secrets**, and set your local configuration.

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=HobbyHub;Trusted_Connection=True;TrustServerCertificate=True"
     },
     "AdminBootstrap": {
       "Email": "admin@example.test",
       "Password": "<choose your local admin password>"
     },
     "CliqSandbox": {
       "UseLocalDemo": true
     }
   }
   ```

   Adjust the SQL Server instance to match your machine. CliQ local demo mode simulates checkout without moving money.

   PayPal Sandbox is optional. Add the keys of a **Sandbox** app from developer.paypal.com under Apps & Credentials to the same User Secrets file. Without them, only CliQ is shown.

   ```json
   "PayPalSandbox": {
     "ClientId": "your sandbox client ID",
     "ClientSecret": "your sandbox secret"
   }
   ```

2. In Visual Studio's **Package Manager Console**, select **Hobby Hub** as the default project and run `Update-Database`. The migrations create the schema and load the baseline hobby catalog.
3. Create the local admin and community pages.

   ```powershell
   dotnet run --project "Hobby Hub/Hobby Hub.csproj" -- --seed-admin
   dotnet run --project "Hobby Hub/Hobby Hub.csproj" -- --seed-communities
   ```

4. Run the web project with the `https` profile and open [HobbyHub](https://localhost:7100). Sign in with the admin credentials you set in User Secrets.

The built-in artwork comes from `wwwroot`. Local accounts, organizer uploads, and test transactions belong to the database or local application storage. Live email and AI provider calls require their own User Secrets.
