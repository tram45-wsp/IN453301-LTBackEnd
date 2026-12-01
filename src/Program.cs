using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối DefaultConnection.");

// 1. GET: Xem danh sách đăng ký của một khoá học
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId) =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    // Kiểm tra khoá học có tồn tại không
    await using (var checkCmd = new NpgsqlCommand("SELECT 1 FROM courses WHERE id = @courseId", conn))
    {
        checkCmd.Parameters.AddWithValue("courseId", courseId);
        if (await checkCmd.ExecuteScalarAsync() is null)
        {
            return Results.Problem(
                title: "Course Not Found",
                detail: $"Không tìm thấy khoá học có ID {courseId}.",
                statusCode: StatusCodes.Status404NotFound);
        }
    }

    const string sql = """
        SELECT r.id, r.member_id, m.full_name, r.course_id, r.status
        FROM registrations r
        JOIN members m ON r.member_id = m.id
        WHERE r.course_id = @courseId
        ORDER BY r.id ASC;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var danhSach = new List<object>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        danhSach.Add(new
        {
            id = reader.GetInt32(0),
            memberId = reader.GetInt32(1),
            memberName = reader.GetString(2),
            courseId = reader.GetInt32(3),
            status = reader.GetString(4)
        });
    }

    return Results.Ok(danhSach);
});

// 2. POST: Tạo đăng ký mới
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (int courseId, CreateRegistrationRequest req) =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    const string insertSql = """
        INSERT INTO registrations (member_id, course_id, status)
        VALUES (@memberId, @courseId, 'pending')
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var cmd = new NpgsqlCommand(insertSql, conn);
        cmd.Parameters.AddWithValue("memberId", req.MemberId);
        cmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var created = new
        {
            id = reader.GetInt32(0),
            memberId = reader.GetInt32(1),
            courseId = reader.GetInt32(2),
            status = reader.GetString(3)
        };

        return Results.Created($"/api/v1/registrations/{created.id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return Results.Problem(
            type: "https://eduhub.example.com/probs/duplicate-registration",
            title: "Duplicate Registration",
            detail: $"Thành viên có ID {req.MemberId} đã đăng ký khoá học có ID {courseId} trước đó.",
            statusCode: StatusCodes.Status409Conflict);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
    {
        return Results.Problem(
            title: "Resource Not Found",
            detail: "Mã thành viên hoặc mã khoá học không tồn tại.",
            statusCode: StatusCodes.Status404NotFound);
    }
});

// 3. PATCH: Xác nhận hoặc huỷ đăng ký
app.MapPatch("/api/v1/registrations/{registrationId:int}", async (int registrationId, UpdateStatusRequest req) =>
{
    if (req.Status is not ("confirmed" or "cancelled"))
    {
        return Results.Problem(
            title: "Invalid Status",
            detail: "Trạng thái chỉ chấp nhận 'confirmed' hoặc 'cancelled'.",
            statusCode: StatusCodes.Status400BadRequest);
    }

    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    const string updateSql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @id
        RETURNING id, member_id, course_id, status;
        """;

    await using var cmd = new NpgsqlCommand(updateSql, conn);
    cmd.Parameters.AddWithValue("status", req.Status);
    cmd.Parameters.AddWithValue("id", registrationId);

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.Problem(
            title: "Registration Not Found",
            detail: $"Không tìm thấy phiếu đăng ký có ID {registrationId}.",
            statusCode: StatusCodes.Status404NotFound);
    }

    return Results.Ok(new
    {
        id = reader.GetInt32(0),
        memberId = reader.GetInt32(1),
        courseId = reader.GetInt32(2),
        status = reader.GetString(3)
    });
});

app.Run();

record CreateRegistrationRequest(int MemberId);
record UpdateStatusRequest(string Status);
