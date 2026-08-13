namespace project_management_system.Services
{
    public class FileStorageService : IFileStorageService
    {
        private static readonly string[] DefaultAllowedExtensions =
        {
            ".png", ".jpg", ".jpeg", ".gif", ".webp", ".pdf",
            ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt", ".csv", ".md", ".zip"
        };

        private readonly string _rootPath;
        private readonly HashSet<string> _allowedExtensions;
        // Value null == unlimited (configured as -1).
        private readonly Dictionary<string, long?> _departmentMaxSizeBytes;
        private readonly ILogger<FileStorageService> _logger;

        public FileStorageService(IConfiguration config, IHostEnvironment env, ILogger<FileStorageService> logger)
        {
            _logger = logger;

            var configured = config["FileStorage:RootPath"];
            if (string.IsNullOrWhiteSpace(configured))
                configured = Path.Combine("App_Data", "uploads");

            _rootPath = Path.IsPathRooted(configured)
                ? configured
                : Path.Combine(env.ContentRootPath, configured);

            var extensions = config.GetSection("FileStorage:AllowedExtensions").Get<string[]>();
            if (extensions == null || extensions.Length == 0)
                extensions = DefaultAllowedExtensions;

            _allowedExtensions = new HashSet<string>(
                extensions.Select(e => e.Trim().ToLowerInvariant()),
                StringComparer.OrdinalIgnoreCase);

            MaxSizeBytes = long.TryParse(config["FileStorage:MaxSizeBytes"], out var max)
                ? Normalize(max)
                : 10 * 1024 * 1024;

            // Departments with a limit other than the default; -1 means no limit at all.
            var perDepartment = config.GetSection("FileStorage:DepartmentMaxSizeBytes")
                .Get<Dictionary<string, long>>();
            _departmentMaxSizeBytes = perDepartment == null
                ? new Dictionary<string, long?>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, long?>(
                    perDepartment.Where(kv => kv.Value > 0 || kv.Value == -1)
                                 .ToDictionary(kv => kv.Key.Trim(), kv => Normalize(kv.Value)),
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>-1 means unlimited; anything else non-positive falls back to the 10 MB default.</summary>
        private static long? Normalize(long configured) =>
            configured == -1 ? null : configured > 0 ? configured : 10 * 1024 * 1024;

        public long? MaxSizeBytes { get; }

        public IReadOnlyCollection<string> AllowedExtensions => _allowedExtensions;

        public long? MaxSizeBytesFor(string? department, long? userOverrideBytes = null)
        {
            // A per-account override set by an admin beats the department rule.
            if (userOverrideBytes.HasValue) return Normalize(userOverrideBytes.Value);

            if (string.IsNullOrWhiteSpace(department)) return MaxSizeBytes;
            return _departmentMaxSizeBytes.TryGetValue(department.Trim(), out var limit)
                ? limit
                : MaxSizeBytes;
        }

        public bool IsExtensionAllowed(string extension) =>
            !string.IsNullOrWhiteSpace(extension) && _allowedExtensions.Contains(extension);

        public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
        {
            Directory.CreateDirectory(_rootPath);

            // The client filename never touches the path — only the validated extension does.
            var storedFileName = Guid.NewGuid().ToString("N") + extension;
            var fullPath = Path.Combine(_rootPath, storedFileName);

            await using (var target = File.Create(fullPath))
            {
                await content.CopyToAsync(target, ct);
            }

            return storedFileName;
        }

        public Stream? OpenRead(string storedFileName)
        {
            var fullPath = ResolveStoredPath(storedFileName);
            if (fullPath == null || !File.Exists(fullPath)) return null;
            return File.OpenRead(fullPath);
        }

        public void Delete(string storedFileName)
        {
            var fullPath = ResolveStoredPath(storedFileName);
            if (fullPath == null || !File.Exists(fullPath)) return;

            try
            {
                File.Delete(fullPath);
            }
            catch (IOException ex)
            {
                // The metadata row is already soft-deleted; a locked file is not worth failing the request over.
                _logger.LogWarning(ex, "Could not delete stored file {StoredFileName}", storedFileName);
            }
        }

        /// <summary>
        /// Maps a stored name to its full path, refusing anything that would escape the root
        /// (defence in depth — stored names are generated, but the DB value is still untrusted input).
        /// </summary>
        private string? ResolveStoredPath(string storedFileName)
        {
            if (string.IsNullOrWhiteSpace(storedFileName)) return null;
            if (storedFileName != Path.GetFileName(storedFileName)) return null;
            return Path.Combine(_rootPath, storedFileName);
        }
    }
}
