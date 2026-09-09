using Dziekanat.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

namespace GrpcClientDemo;

/// Klient demonstracyjny uslugi gRPC dziekanatu (Lab 10).
///
/// Uruchomienie (API musi juz dzialac):
///   dotnet run --project Web
///   dotnet run --project GrpcClientDemo
///
/// Adres mozna nadpisac: dotnet run --project GrpcClientDemo -- https://localhost:7077
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var address = args.FirstOrDefault() ?? "https://localhost:7077";

        Console.WriteLine("=== Klient gRPC dziekanatu ===");
        Console.WriteLine($"Serwer: {address}");
        Console.WriteLine();

        // Certyfikat deweloperski localhost jest samopodpisany - w demie akceptujemy go
        // swiadomie. W produkcji nigdy tak nie robimy.
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };

        using var channel = GrpcChannel.ForAddress(address,
            new GrpcChannelOptions { HttpHandler = handler });

        var client = new StudentsService.StudentsServiceClient(channel);

        try
        {
            Console.WriteLine("--- ListStudents(page: 1, size: 5) ---");
            var list = await client.ListStudentsAsync(new ListStudentsRequest { Page = 1, Size = 5 });

            Console.WriteLine($"Studentow w bazie: {list.TotalCount} (strona {list.Page}, po {list.Size})");
            foreach (var s in list.Students)
            {
                Console.WriteLine($"  {s.LastName,-15} {s.FirstName,-12} {s.ProgramCode}  rok {s.YearOfStudy}  [{s.Status}]");
            }

            if (list.Students.Count == 0)
            {
                Console.WriteLine("Brak studentow - nie ma czego pokazac.");
                return 0;
            }

            var first = list.Students[0];

            Console.WriteLine();
            Console.WriteLine($"--- GetStudent({first.Id}) ---");
            var student = await client.GetStudentAsync(new StudentRequest { StudentId = first.Id });
            Console.WriteLine($"  {student.FirstName} {student.LastName}, {student.Email}");

            Console.WriteLine();
            Console.WriteLine($"--- GetGrades({first.Id}) ---");
            var grades = await client.GetGradesAsync(new StudentRequest { StudentId = first.Id });

            if (grades.Grades.Count == 0)
            {
                Console.WriteLine($"  {grades.StudentName} nie ma jeszcze ocen.");
            }
            else
            {
                Console.WriteLine($"  {grades.StudentName} - srednia {grades.Average:0.00}");
                foreach (var g in grades.Grades)
                {
                    Console.WriteLine($"    {g.CourseName,-30} {g.Value:0.0} ({g.ValueName})  {g.LecturerName}  {g.IssueDate}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("--- Obsluga bledu: nieistniejacy student ---");
            try
            {
                await client.GetStudentAsync(new StudentRequest { StudentId = Guid.NewGuid().ToString() });
                Console.WriteLine("  (nieoczekiwane - serwer powinien byl zwrocic NotFound)");
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                Console.WriteLine($"  OK - serwer zwrocil {ex.StatusCode}: {ex.Status.Detail}");
            }

            Console.WriteLine();
            Console.WriteLine("Gotowe.");
            return 0;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
        {
            Console.WriteLine();
            Console.WriteLine($"Nie mozna polaczyc sie z {address}.");
            Console.WriteLine("Uruchom najpierw API:  dotnet run --project Web");
            return 1;
        }
    }
}
