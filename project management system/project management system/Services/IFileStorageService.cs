namespace project_management_system.Services
{
    public interface IFileStorageService
    {
        /// <summary>
        /// Default max upload size in bytes, from FileStorage:MaxSizeBytes.
        /// Null means unlimited (configured as -1).
        /// </summary>
        long? MaxSizeBytes { get; }

        /// <summary>Allowed extensions, lower-cased and dot-prefixed.</summary>
        IReadOnlyCollection<string> AllowedExtensions { get; }

        /// <summary>
        /// Resolves a user's max upload size, most specific first: the per-account override,
        /// then FileStorage:DepartmentMaxSizeBytes, then <see cref="MaxSizeBytes"/>.
        /// Null means unlimited. <paramref name="userOverrideBytes"/> is null to inherit and
        /// -1 for unlimited.
        /// </summary>
        long? MaxSizeBytesFor(string? department, long? userOverrideBytes = null);

        /// <summary>True if the (lower-cased, dot-prefixed) extension is in FileStorage:AllowedExtensions.</summary>
        bool IsExtensionAllowed(string extension);

        /// <summary>Writes the stream to disk under a generated name and returns that name.</summary>
        Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);

        /// <summary>Opens a stored file for reading, or null if it is missing from disk.</summary>
        Stream? OpenRead(string storedFileName);

        void Delete(string storedFileName);
    }
}
