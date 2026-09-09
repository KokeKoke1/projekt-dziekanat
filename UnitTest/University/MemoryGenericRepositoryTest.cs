using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;
using Infrastructure.Memory.Repositories.University;
using Xunit;

namespace UnitTest.University;

/// Testy jednostkowe generycznego repozytorium w pamieci (Lab 2, zadanie 5).
///
/// Nie dotykaja bazy ani HTTP - sprawdzaja sam kontrakt IGenericRepositoryAsync.
public class MemoryGenericRepositoryTest
{
    private readonly IGenericRepositoryAsync<Student> _repository = new MemoryGenericRepository<Student>();

    private static Student NewStudent(string firstName = "Adam", string lastName = "Testowy") => new()
    {
        FirstName = firstName,
        LastName = lastName,
        Email = $"{firstName.ToLowerInvariant()}@student.wsei.edu.pl",
        Pesel = "03010112345",
        ProgramCode = "INF",
        YearOfStudy = 1,
        Status = StudentStatus.Active
    };

    [Fact]
    public async Task AddAsync_StoresStudentAndReturnsItById()
    {
        var expected = NewStudent();

        await _repository.AddAsync(expected);
        var actual = await _repository.FindByIdAsync(expected.Id);

        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal("Adam", actual.FirstName);
    }

    [Fact]
    public async Task AddAsync_AssignsIdWhenEntityHasNone()
    {
        var student = NewStudent();
        student.Id = Guid.Empty;

        await _repository.AddAsync(student);

        Assert.NotEqual(Guid.Empty, student.Id);
        Assert.NotNull(await _repository.FindByIdAsync(student.Id));
    }

    [Fact]
    public async Task FindByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.FindByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task FindAllAsync_ReturnsEveryStoredStudent()
    {
        await _repository.AddAsync(NewStudent("Adam"));
        await _repository.AddAsync(NewStudent("Ewa"));

        var all = await _repository.FindAllAsync();

        Assert.Equal(2, all.Count);
    }

    [Fact]
    public async Task UpdateAsync_ChangesStoredData()
    {
        var student = NewStudent();
        await _repository.AddAsync(student);

        student.LastName = "Poprawiony";
        student.YearOfStudy = 3;
        await _repository.UpdateAsync(student);

        var actual = await _repository.FindByIdAsync(student.Id);

        Assert.Equal("Poprawiony", actual!.LastName);
        Assert.Equal(3, actual.YearOfStudy);
    }

    [Fact]
    public async Task RemoveByIdAsync_DeletesStudentAndReportsSuccess()
    {
        var student = NewStudent();
        await _repository.AddAsync(student);

        var removed = await _repository.RemoveByIdAsync(student.Id);

        Assert.True(removed);
        Assert.Null(await _repository.FindByIdAsync(student.Id));
    }

    [Fact]
    public async Task RemoveByIdAsync_UnknownId_ReturnsFalse()
    {
        Assert.False(await _repository.RemoveByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task FindPagedAsync_SplitsResultsIntoPages()
    {
        for (var i = 1; i <= 5; i++)
            await _repository.AddAsync(NewStudent($"Student{i}"));

        var firstPage = await _repository.FindPagedAsync(page: 1, pageSize: 2);
        var lastPage = await _repository.FindPagedAsync(page: 3, pageSize: 2);

        Assert.Equal(2, firstPage.Items.Count);
        Assert.Equal(5, firstPage.TotalCount);
        Assert.Equal(3, firstPage.TotalPages);
        Assert.True(firstPage.HasNext);
        Assert.False(firstPage.HasPrevious);

        Assert.Single(lastPage.Items);
        Assert.False(lastPage.HasNext);
        Assert.True(lastPage.HasPrevious);
    }

    [Fact]
    public async Task FindPagedAsync_NormalizesInvalidPagingArguments()
    {
        await _repository.AddAsync(NewStudent());

        var paged = await _repository.FindPagedAsync(page: 0, pageSize: -5);

        Assert.Equal(1, paged.Page);
        Assert.Equal(10, paged.PageSize);
        Assert.Single(paged.Items);
    }
}
