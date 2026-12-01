using Dapper;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Data.Repositories;

public class EquipmentRepository : IEquipmentRepository
{
    private readonly DbConnectionFactory _factory;

    public EquipmentRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<Equipment>> GetAllActiveAsync()
    {
        const string sql = """
            SELECT id AS Id,
                   inventory_number AS InventoryNumber,
                   name AS Name,
                   department AS Department,
                   is_deleted AS IsDeleted
            FROM equipment
            WHERE is_deleted = FALSE
            ORDER BY inventory_number;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        var list = await conn.QueryAsync<Equipment>(sql);
        return list.ToList();
    }

    public async Task<Equipment?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT id AS Id,
                   inventory_number AS InventoryNumber,
                   name AS Name,
                   department AS Department,
                   is_deleted AS IsDeleted
            FROM equipment
            WHERE id = @Id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        return await conn.QuerySingleOrDefaultAsync<Equipment>(sql, new { Id = id });
    }

    public async Task<int> CreateAsync(Equipment equipment)
    {
        const string sql = """
            INSERT INTO equipment (inventory_number, name, department, is_deleted)
            VALUES (@InventoryNumber, @Name, @Department, FALSE)
            RETURNING id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(sql, equipment);
    }

    public async Task SoftDeleteAsync(int id)
    {
        const string sql = """
            UPDATE equipment
            SET is_deleted = TRUE
            WHERE id = @Id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await conn.ExecuteAsync(sql, new { Id = id }, tx);
        await tx.CommitAsync();
    }
}
