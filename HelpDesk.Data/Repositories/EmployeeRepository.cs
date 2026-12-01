using Dapper;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Data.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly DbConnectionFactory _factory;

    public EmployeeRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Employee>> GetAllActiveAsync()
    {
        const string sql = """
            SELECT id AS Id,
                   full_name AS FullName,
                   position AS Position,
                   department AS Department,
                   is_deleted AS IsDeleted
            FROM employees
            WHERE is_deleted = FALSE
            ORDER BY full_name;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        var list = await conn.QueryAsync<Employee>(sql);
        return list.ToList();
    }

    public async Task<Employee?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT id AS Id,
                   full_name AS FullName,
                   position AS Position,
                   department AS Department,
                   is_deleted AS IsDeleted
            FROM employees
            WHERE id = @Id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<Employee>(sql, new { Id = id });
    }

    public async Task<int> CreateAsync(Employee employee)
    {
        const string sql = """
            INSERT INTO employees (full_name, position, department, is_deleted)
            VALUES (@FullName, @Position, @Department, FALSE)
            RETURNING id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(sql, employee);
    }

    public async Task SoftDeleteAsync(int id)
    {
        const string sql = """
            UPDATE employees
            SET is_deleted = TRUE
            WHERE id = @Id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await conn.ExecuteAsync(sql, new { Id = id }, tx);
        await tx.CommitAsync();
    }
}
