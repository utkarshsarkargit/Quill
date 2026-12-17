using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace SqliteSpike;

public class Folder
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Note> Notes { get; set; } = [];
}

public class Note
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int FolderId { get; set; }
    public Folder Folder { get; set; } = null!;
}

public class SpikeDbContext : DbContext
{
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<Note> Notes => Set<Note>();

    private readonly string _dbPath;

    public SpikeDbContext()
    {
        _dbPath = "spike-design.db";
    }

    public SpikeDbContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Note>()
            .HasOne(n => n.Folder)
            .WithMany(f => f.Notes)
            .HasForeignKey(n => n.FolderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public static class Program
{
    public static int Main()
    {
        var outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "output"));
        var dbDir = Path.Combine(outDir, "db-test");
        var movedDir = Path.Combine(outDir, "db-test-moved");
        var backupPath = Path.Combine(outDir, "backup.db");

        if (Directory.Exists(dbDir)) Directory.Delete(dbDir, true);
        if (Directory.Exists(movedDir)) Directory.Delete(movedDir, true);
        if (File.Exists(backupPath)) File.Delete(backupPath);
        Directory.CreateDirectory(dbDir);

        var dbPath = Path.Combine(dbDir, "project.db");

        using (var db = new SpikeDbContext(dbPath))
        {
            // 1. Migrate & insert rows
            db.Database.Migrate();
            db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
            var f1 = new Folder { Name = "Manuscript" };
            f1.Notes.Add(new Note { Title = "Chapter 1" });
            f1.Notes.Add(new Note { Title = "Chapter 2" });
            db.Folders.Add(f1);
            db.SaveChanges();

            // 2. Print PRAGMA journal_mode and list files
            var conn = db.Database.GetDbConnection();
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA journal_mode;";
                Console.WriteLine($"journal_mode: {cmd.ExecuteScalar()}");
            }
            Console.WriteLine($"Files in db-test: {string.Join(", ", Directory.GetFiles(dbDir).Select(Path.GetFileName))}");

            // 3. Commit more rows while open, then BackupDatabase
            db.Notes.Add(new Note { Title = "Chapter 3", FolderId = f1.Id });
            db.SaveChanges();

            using (var dest = new SqliteConnection($"Data Source={backupPath};Pooling=False"))
            {
                dest.Open();
                ((SqliteConnection)conn).BackupDatabase(dest);
            }

            // 4. Check backup: integrity_check, foreign_key_check, row counts
            using (var checkConn = new SqliteConnection($"Data Source={backupPath};Pooling=False"))
            {
                checkConn.Open();
                using var integrityCmd = checkConn.CreateCommand();
                integrityCmd.CommandText = "PRAGMA integrity_check;";
                Console.WriteLine($"Backup integrity_check: {integrityCmd.ExecuteScalar()}");

                using var fkCmd = checkConn.CreateCommand();
                fkCmd.CommandText = "PRAGMA foreign_key_check;";
                using var reader = fkCmd.ExecuteReader();
                Console.WriteLine($"Backup foreign_key_check empty: {!reader.HasRows}");

                using var countCmd = checkConn.CreateCommand();
                countCmd.CommandText = "SELECT COUNT(*) FROM Notes;";
                Console.WriteLine($"Backup Notes count: {countCmd.ExecuteScalar()} (expected 3)");
            }

            // 5. Confirm FK violation is rejected
            try
            {
                db.Database.ExecuteSqlRaw("INSERT INTO Notes (Title, FolderId) VALUES ('Orphan', 9999);");
                Console.WriteLine("FK violation test: FAIL (accepted)");
            }
            catch (SqliteException ex)
            {
                Console.WriteLine($"FK violation test: PASS (rejected: {ex.SqliteErrorCode})");
            }
        }

        // 6. Dispose everything, try Directory.Move without ClearAllPools, then with ClearAllPools
        try
        {
            Directory.Move(dbDir, movedDir);
            Console.WriteLine("Directory.Move without ClearAllPools: SUCCEEDED (unexpected)");
            Directory.Move(movedDir, dbDir);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Directory.Move without ClearAllPools: FAILED ({ex.GetType().Name})");
        }

        SqliteConnection.ClearAllPools();
        Directory.Move(dbDir, movedDir);
        Console.WriteLine($"Directory.Move after ClearAllPools: SUCCEEDED (exists={Directory.Exists(movedDir)})");
        Directory.Move(movedDir, dbDir);

        return 0;
    }
}
