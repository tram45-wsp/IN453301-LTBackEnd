using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// GET /api/v1/courses/{courseId}/registrations
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId, HttpContext http, NpgsqlDataSource db) =>
{
    if (courseId <= 0)
    {
        return BadRequestProblem("Invalid courseId", "courseId must be a positive integer.", http.Request.Path);
    }

    await using var conn = await db.OpenConnectionAsync();

    if (!await CourseExistsAsync(conn, courseId))
    {
        return NotFoundProblem("Course not found", $"Course {courseId} was not found.", http.Request.Path);
    }

    const string sql = """
        SELECT r.id, r.member_id, m.full_name, m.email, r.course_id, r.status, r.registered_at
        FROM registrations r
        JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var list = new List<CourseRegistrationItem>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new CourseRegistrationItem(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetString(5),
            reader.GetFieldValue<DateTimeOffset>(6)));
    }

    return Results.Ok(list);
});

// GET /api/v1/registrations/{registrationId}
app.MapGet("/api/v1/registrations/{registrationId:int}", async (int registrationId, HttpContext http, NpgsqlDataSource db) =>
{
    if (registrationId <= 0)
    {
        return BadRequestProblem("Invalid registrationId", "registrationId must be a positive integer.", http.Request.Path);
    }

    await using var conn = await db.OpenConnectionAsync();
    var registration = await GetRegistrationByIdAsync(conn, registrationId);
    return registration is null
        ? NotFoundProblem("Registration not found", $"Registration {registrationId} was not found.", http.Request.Path)
        : Results.Ok(registration);
});

// POST /api/v1/courses/{courseId}/registrations
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (
    int courseId,
    CreateRegistrationRequest? request,
    HttpContext http,
    NpgsqlDataSource db) =>
{
    if (courseId <= 0)
    {
        return BadRequestProblem("Invalid courseId", "courseId must be a positive integer.", http.Request.Path);
    }

    if (request is null || request.MemberId <= 0)
    {
        return BadRequestProblem("Invalid request body", "memberId must be a positive integer.", http.Request.Path);
    }

    await using var conn = await db.OpenConnectionAsync();

    var capacity = await GetCourseCapacityAsync(conn, courseId);
    if (capacity is null)
    {
        return NotFoundProblem("Course not found", $"Course {courseId} was not found.", http.Request.Path);
    }

    if (!await MemberExistsAsync(conn, request.MemberId))
    {
        return NotFoundProblem("Member not found", $"Member {request.MemberId} was not found.", http.Request.Path);
    }

    var activeCount = await CountCourseRegistrationsAsync(conn, courseId, includePending: true);
    if (activeCount >= capacity.Value)
    {
        return ConflictProblem(
            "Course capacity reached",
            $"Course {courseId} has reached its capacity of {capacity.Value}.",
            http.Request.Path);
    }

    const string insertSql = """
        INSERT INTO registrations (member_id, course_id)
        VALUES (@memberId, @courseId)
        RETURNING id, member_id, course_id, status, registered_at;
        """;

    try
    {
        await using var cmd = new NpgsqlCommand(insertSql, conn);
        cmd.Parameters.AddWithValue("memberId", request.MemberId);
        cmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        var created = ReadRegistration(reader);

        return Results.Created($"/api/v1/registrations/{created.Id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return ConflictProblem(
            "Duplicate registration",
            $"Member {request.MemberId} is already registered for course {courseId}.",
            http.Request.Path);
    }
});

// PATCH /api/v1/registrations/{registrationId}
app.MapPatch("/api/v1/registrations/{registrationId:int}", async (
    int registrationId,
    UpdateRegistrationStatusRequest? request,
    HttpContext http,
    NpgsqlDataSource db) =>
{
    if (registrationId <= 0)
    {
        return BadRequestProblem("Invalid registrationId", "registrationId must be a positive integer.", http.Request.Path);
    }

    var nextStatus = request?.Status?.Trim().ToLowerInvariant();
    if (nextStatus is not ("confirmed" or "cancelled"))
    {
        return BadRequestProblem(
            "Invalid status",
            "status must be either 'confirmed' or 'cancelled'.",
            http.Request.Path);
    }

    await using var conn = await db.OpenConnectionAsync();

    var existing = await GetRegistrationByIdAsync(conn, registrationId);
    if (existing is null)
    {
        return NotFoundProblem("Registration not found", $"Registration {registrationId} was not found.", http.Request.Path);
    }

    if (nextStatus == "confirmed")
    {
        if (existing.Status == "cancelled")
        {
            return ConflictProblem(
                "Invalid status transition",
                $"Registration {registrationId} has already been cancelled and cannot be confirmed.",
                http.Request.Path);
        }

        if (existing.Status != "confirmed")
        {
            var capacity = await GetCourseCapacityAsync(conn, existing.CourseId);
            var confirmedCount = await CountCourseRegistrationsAsync(conn, existing.CourseId, includePending: false);
            if (capacity is not null && confirmedCount >= capacity.Value)
            {
                return ConflictProblem(
                    "Course capacity reached",
                    $"Course {existing.CourseId} has reached its confirmed capacity of {capacity.Value}.",
                    http.Request.Path);
            }
        }
    }

    const string updateSql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @registrationId
        RETURNING id, member_id, course_id, status, registered_at;
        """;

    await using var cmd = new NpgsqlCommand(updateSql, conn);
    cmd.Parameters.AddWithValue("status", nextStatus);
    cmd.Parameters.AddWithValue("registrationId", registrationId);

    await using var reader = await cmd.ExecuteReaderAsync();
    await reader.ReadAsync();
    var updated = ReadRegistration(reader);

    return Results.Ok(updated);
});

// DELETE /api/v1/registrations/{registrationId}
app.MapDelete("/api/v1/registrations/{registrationId:int}", async (int registrationId, HttpContext http, NpgsqlDataSource db) =>
{
    if (registrationId <= 0)
    {
        return BadRequestProblem("Invalid registrationId", "registrationId must be a positive integer.", http.Request.Path);
    }

    await using var conn = await db.OpenConnectionAsync();

    var existing = await GetRegistrationByIdAsync(conn, registrationId);
    if (existing is null)
    {
        return NotFoundProblem("Registration not found", $"Registration {registrationId} was not found.", http.Request.Path);
    }

    if (existing.Status == "cancelled")
    {
        return ConflictProblem(
            "Already cancelled",
            $"Registration {registrationId} is already cancelled.",
            http.Request.Path);
    }

    const string cancelSql = """
        UPDATE registrations
        SET status = 'cancelled'
        WHERE id = @registrationId;
        """;

    await using var cmd = new NpgsqlCommand(cancelSql, conn);
    cmd.Parameters.AddWithValue("registrationId", registrationId);
    await cmd.ExecuteNonQueryAsync();

    return Results.NoContent();
});

app.Run();

static async Task<bool> CourseExistsAsync(NpgsqlConnection conn, int courseId)
    => await GetCourseCapacityAsync(conn, courseId) is not null;

static async Task<int?> GetCourseCapacityAsync(NpgsqlConnection conn, int courseId)
{
    const string sql = "SELECT capacity FROM courses WHERE id = @courseId;";
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    var result = await cmd.ExecuteScalarAsync();
    return result is null or DBNull ? null : Convert.ToInt32(result);
}

static async Task<bool> MemberExistsAsync(NpgsqlConnection conn, int memberId)
{
    const string sql = "SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId);";
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("memberId", memberId);
    return (bool)(await cmd.ExecuteScalarAsync() ?? false);
}

static async Task<int> CountCourseRegistrationsAsync(NpgsqlConnection conn, int courseId, bool includePending)
{
    var sql = includePending
        ? "SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status <> 'cancelled';"
        : "SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status = 'confirmed';";

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    return Convert.ToInt32(await cmd.ExecuteScalarAsync());
}

static async Task<RegistrationDto?> GetRegistrationByIdAsync(NpgsqlConnection conn, int registrationId)
{
    const string sql = """
        SELECT id, member_id, course_id, status, registered_at
        FROM registrations
        WHERE id = @registrationId;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("registrationId", registrationId);

    await using var reader = await cmd.ExecuteReaderAsync();
    return await reader.ReadAsync() ? ReadRegistration(reader) : null;
}

static RegistrationDto ReadRegistration(NpgsqlDataReader reader) => new(
    reader.GetInt32(0),
    reader.GetInt32(1),
    reader.GetInt32(2),
    reader.GetString(3),
    reader.GetFieldValue<DateTimeOffset>(4));

static IResult BadRequestProblem(string title, string detail, string instance) => Results.Problem(
    type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
    title: title,
    detail: detail,
    statusCode: StatusCodes.Status400BadRequest,
    instance: instance);

static IResult NotFoundProblem(string title, string detail, string instance) => Results.Problem(
    type: "https://tools.ietf.org/html/rfc9110#section-15.5.5",
    title: title,
    detail: detail,
    statusCode: StatusCodes.Status404NotFound,
    instance: instance);

static IResult ConflictProblem(string title, string detail, string instance) => Results.Problem(
    type: "https://tools.ietf.org/html/rfc9110#section-15.5.10",
    title: title,
    detail: detail,
    statusCode: StatusCodes.Status409Conflict,
    instance: instance);

public sealed record CreateRegistrationRequest(int MemberId);
public sealed record UpdateRegistrationStatusRequest(string Status);
public sealed record RegistrationDto(int Id, int MemberId, int CourseId, string Status, DateTimeOffset RegisteredAt);
public sealed record CourseRegistrationItem(
    int Id,
    int MemberId,
    string MemberName,
    string MemberEmail,
    int CourseId,
    string Status,
    DateTimeOffset RegisteredAt);
