using System.Text;
using Dapper;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Data.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly DbConnectionFactory _factory;

    public TicketRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    private sealed class TicketRow
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public int EquipmentId { get; set; }
        public int? AssigneeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Priority { get; set; } = "Normal";
        public string Status { get; set; } = "New";
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? ClosedAt { get; set; }
        public string? AuthorName { get; set; }
        public string? EquipmentName { get; set; }
        public string? EquipmentInventoryNumber { get; set; }
        public string? AssigneeName { get; set; }
    }

    private sealed class HistoryRow
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = "New";
        public DateTimeOffset ChangedAt { get; set; }
        public int? ChangedById { get; set; }
        public string? ChangedByName { get; set; }
    }

    private static Ticket MapTicket(TicketRow r) => new()
    {
        Id = r.Id,
        AuthorId = r.AuthorId,
        EquipmentId = r.EquipmentId,
        AssigneeId = r.AssigneeId,
        Title = r.Title,
        Description = r.Description,
        Priority = Enum.Parse<Priority>(r.Priority),
        Status = Enum.Parse<Status>(r.Status),
        CreatedAt = r.CreatedAt.ToUniversalTime(),
        ClosedAt = r.ClosedAt?.ToUniversalTime(),
        AuthorName = r.AuthorName,
        EquipmentName = r.EquipmentName,
        EquipmentInventoryNumber = r.EquipmentInventoryNumber,
        AssigneeName = r.AssigneeName
    };

    public async Task<Ticket?> GetByIdAsync(int id)
    {
        const string ticketSql = """
            SELECT t.id AS Id,
                   t.author_id AS AuthorId,
                   t.equipment_id AS EquipmentId,
                   t.assignee_id AS AssigneeId,
                   t.title AS Title,
                   t.description AS Description,
                   t.priority AS Priority,
                   t.status AS Status,
                   t.created_at AS CreatedAt,
                   t.closed_at AS ClosedAt,
                   a.full_name AS AuthorName,
                   eq.name AS EquipmentName,
                   eq.inventory_number AS EquipmentInventoryNumber,
                   ass.full_name AS AssigneeName
            FROM tickets t
            JOIN employees a ON a.id = t.author_id
            JOIN equipment eq ON eq.id = t.equipment_id
            LEFT JOIN employees ass ON ass.id = t.assignee_id
            WHERE t.id = @Id;
            """;

        const string historySql = """
            SELECT h.id AS Id,
                   h.ticket_id AS TicketId,
                   h.from_status AS FromStatus,
                   h.to_status AS ToStatus,
                   h.changed_at AS ChangedAt,
                   h.changed_by_id AS ChangedById,
                   e.full_name AS ChangedByName
            FROM ticket_status_history h
            LEFT JOIN employees e ON e.id = h.changed_by_id
            WHERE h.ticket_id = @Id
            ORDER BY h.changed_at ASC, h.id ASC;
            """;

        const string commentsSql = """
            SELECT c.id AS Id,
                   c.ticket_id AS TicketId,
                   c.author_id AS AuthorId,
                   e.full_name AS AuthorName,
                   c.body AS Body,
                   c.created_at AS CreatedAt
            FROM comments c
            JOIN employees e ON e.id = c.author_id
            WHERE c.ticket_id = @Id
            ORDER BY c.created_at ASC, c.id ASC;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        var row = await conn.QuerySingleOrDefaultAsync<TicketRow>(ticketSql, new { Id = id });
        if (row is null)
            return null;

        var ticket = MapTicket(row);

        var historyRows = await conn.QueryAsync<HistoryRow>(historySql, new { Id = id });
        ticket.StatusHistory = historyRows.Select(h => new StatusHistory
        {
            Id = h.Id,
            TicketId = h.TicketId,
            FromStatus = string.IsNullOrEmpty(h.FromStatus) ? null : Enum.Parse<Status>(h.FromStatus),
            ToStatus = Enum.Parse<Status>(h.ToStatus),
            ChangedAt = h.ChangedAt.ToUniversalTime(),
            ChangedById = h.ChangedById,
            ChangedByName = h.ChangedByName
        }).ToList();

        var comments = await conn.QueryAsync<TicketComment>(commentsSql, new { Id = id });
        ticket.Comments = comments.ToList();

        return ticket;
    }

    public async Task<IReadOnlyList<Ticket>> GetAllAsync(TicketFilter? filter = null)
    {
        var sb = new StringBuilder("""
            SELECT t.id AS Id,
                   t.author_id AS AuthorId,
                   t.equipment_id AS EquipmentId,
                   t.assignee_id AS AssigneeId,
                   t.title AS Title,
                   t.description AS Description,
                   t.priority AS Priority,
                   t.status AS Status,
                   t.created_at AS CreatedAt,
                   t.closed_at AS ClosedAt,
                   a.full_name AS AuthorName,
                   eq.name AS EquipmentName,
                   eq.inventory_number AS EquipmentInventoryNumber,
                   ass.full_name AS AssigneeName
            FROM tickets t
            JOIN employees a ON a.id = t.author_id
            JOIN equipment eq ON eq.id = t.equipment_id
            LEFT JOIN employees ass ON ass.id = t.assignee_id
            WHERE 1 = 1
            """);

        var parameters = new DynamicParameters();

        if (filter is not null)
        {
            if (filter.Status.HasValue)
            {
                sb.Append(" AND t.status = @Status");
                parameters.Add("Status", filter.Status.Value.ToString());
            }
            if (filter.Priority.HasValue)
            {
                sb.Append(" AND t.priority = @Priority");
                parameters.Add("Priority", filter.Priority.Value.ToString());
            }
            if (filter.AssigneeId.HasValue)
            {
                sb.Append(" AND t.assignee_id = @AssigneeId");
                parameters.Add("AssigneeId", filter.AssigneeId.Value);
            }
            if (filter.CreatedFrom.HasValue)
            {
                sb.Append(" AND t.created_at >= @CreatedFrom");
                parameters.Add("CreatedFrom", filter.CreatedFrom.Value.ToUniversalTime());
            }
            if (filter.CreatedTo.HasValue)
            {
                sb.Append(" AND t.created_at <= @CreatedTo");
                parameters.Add("CreatedTo", filter.CreatedTo.Value.ToUniversalTime());
            }
        }

        sb.Append(" ORDER BY t.created_at DESC, t.id DESC;");

        await using var conn = await _factory.OpenConnectionAsync();
        var rows = await conn.QueryAsync<TicketRow>(sb.ToString(), parameters);
        return rows.Select(MapTicket).ToList();
    }

    public async Task<int> CreateAsync(Ticket ticket)
    {
        const string insertTicketSql = """
            INSERT INTO tickets (author_id, equipment_id, assignee_id, title, description, priority, status, created_at)
            VALUES (@AuthorId, @EquipmentId, @AssigneeId, @Title, @Description, @Priority, @Status, @CreatedAt)
            RETURNING id;
            """;

        const string insertHistorySql = """
            INSERT INTO ticket_status_history (ticket_id, from_status, to_status, changed_at, changed_by_id)
            VALUES (@TicketId, NULL, @ToStatus, @ChangedAt, @ChangedById);
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        var id = await conn.ExecuteScalarAsync<int>(insertTicketSql, new
        {
            ticket.AuthorId,
            ticket.EquipmentId,
            ticket.AssigneeId,
            ticket.Title,
            ticket.Description,
            Priority = ticket.Priority.ToString(),
            Status = ticket.Status.ToString(),
            CreatedAt = ticket.CreatedAt.ToUniversalTime()
        }, tx);

        await conn.ExecuteAsync(insertHistorySql, new
        {
            TicketId = id,
            ToStatus = ticket.Status.ToString(),
            ChangedAt = ticket.CreatedAt.ToUniversalTime(),
            ChangedById = ticket.AuthorId
        }, tx);

        await tx.CommitAsync();
        ticket.Id = id;
        return id;
    }

    public async Task UpdateAsync(Ticket ticket)
    {
        const string sql = """
            UPDATE tickets
            SET title = @Title,
                description = @Description,
                priority = @Priority,
                equipment_id = @EquipmentId,
                assignee_id = @AssigneeId
            WHERE id = @Id;
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            ticket.Id,
            ticket.Title,
            ticket.Description,
            Priority = ticket.Priority.ToString(),
            ticket.EquipmentId,
            ticket.AssigneeId
        });
    }

    public async Task ChangeStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry)
    {
        const string updateTicketSql = """
            UPDATE tickets
            SET status = @Status,
                closed_at = @ClosedAt
            WHERE id = @Id;
            """;

        const string insertHistorySql = """
            INSERT INTO ticket_status_history (ticket_id, from_status, to_status, changed_at, changed_by_id)
            VALUES (@TicketId, @FromStatus, @ToStatus, @ChangedAt, @ChangedById);
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync(updateTicketSql, new
        {
            ticket.Id,
            Status = ticket.Status.ToString(),
            ClosedAt = ticket.ClosedAt?.ToUniversalTime()
        }, tx);

        await conn.ExecuteAsync(insertHistorySql, new
        {
            TicketId = ticket.Id,
            FromStatus = historyEntry.FromStatus?.ToString(),
            ToStatus = historyEntry.ToStatus.ToString(),
            ChangedAt = historyEntry.ChangedAt.ToUniversalTime(),
            historyEntry.ChangedById
        }, tx);

        await tx.CommitAsync();
    }

    public async Task AddCommentAsync(TicketComment comment)
    {
        const string sql = """
            INSERT INTO comments (ticket_id, author_id, body, created_at)
            VALUES (@TicketId, @AuthorId, @Body, @CreatedAt);
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        await conn.ExecuteAsync(sql, new
        {
            comment.TicketId,
            comment.AuthorId,
            comment.Body,
            CreatedAt = comment.CreatedAt.ToUniversalTime()
        });
    }

    public async Task<bool> HasOpenTicketsForAssigneeAsync(int employeeId)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM tickets
                WHERE assignee_id = @EmployeeId
                  AND status NOT IN ('Closed', 'Cancelled')
            );
            """;

        await using var conn = await _factory.OpenConnectionAsync();
        return await conn.ExecuteScalarAsync<bool>(sql, new { EmployeeId = employeeId });
    }
}
