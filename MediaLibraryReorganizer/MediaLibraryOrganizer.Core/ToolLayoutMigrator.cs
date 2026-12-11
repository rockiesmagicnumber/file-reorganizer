// <copyright file="ToolLayoutMigrator.cs" company="SokkaCorp">
// Copyright (c) SokkaCorp. All rights reserved.
// </copyright>

namespace SokkaCorp.MediaLibraryOrganizer.Lib
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Serilog;

    /// <summary>
    /// Moves legacy library layouts into <c>{output}/SokkaCorp/MediaLibrary</c>.
    /// </summary>
    public static class ToolLayoutMigrator
    {
        private static readonly string[] StateEntryNames =
        {
            Constants.RuntimeDirectories.LogDirectoryName,
            Constants.RuntimeDirectories.UnzippedDirectoryName,
            "jsonBackup.json",
            "jsonBackup.json.pre-migration.bak",
        };

        /// <summary>
        /// Detects and migrates legacy layouts:
        /// <c>{output}/MediaLibrary/{Processed,Errors,Duplicates,Unzipped}</c>,
        /// and <c>{output}/MediaLibrary/SokkaCorp/*</c>. A legacy <c>{output}/Original</c> is left untouched.
        /// </summary>
        /// <param name="outputParent">The user-provided <c>--output</c> parent.</param>
        /// <param name="mediaLibraryRoot"><c>{output}/SokkaCorp/MediaLibrary</c> (the destination).</param>
        /// <param name="errors">Collected migration failures.</param>
        public static void MigrateIfNeeded(DirectoryInfo outputParent, DirectoryInfo mediaLibraryRoot, List<Exception> errors)
        {
            if (outputParent == null)
            {
                throw new ArgumentNullException(nameof(outputParent));
            }

            if (mediaLibraryRoot == null)
            {
                throw new ArgumentNullException(nameof(mediaLibraryRoot));
            }

            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }

            DirectoryInfo companyDir = mediaLibraryRoot.Parent
                ?? throw new InvalidOperationException("Media library root has no parent directory.");

            string legacyRoot = Path.Combine(outputParent.FullName, Constants.RuntimeDirectories.MediaLibraryDirectoryName);
            string legacyInner = Path.Combine(legacyRoot, Constants.RuntimeDirectories.SokkaCorpDirectoryName);

            // Guard: never treat the destination as its own legacy source.
            if (string.Equals(Path.GetFullPath(legacyRoot), Path.GetFullPath(mediaLibraryRoot.FullName), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool hasLegacyRoot = Directory.Exists(legacyRoot);
            bool hasStrayState = false;
            foreach (string name in StateEntryNames)
            {
                string candidate = Path.Combine(mediaLibraryRoot.FullName, name);
                if (Directory.Exists(candidate) || File.Exists(candidate))
                {
                    hasStrayState = true;
                    break;
                }
            }

            if (!hasLegacyRoot && !hasStrayState)
            {
                return;
            }

            Log.Information("Legacy layout detected under {Path}; migrating into {Target}.", outputParent.FullName, companyDir.FullName);

            try
            {
                if (Directory.Exists(legacyInner))
                {
                    MergeDirectoryContents(new DirectoryInfo(legacyInner), mediaLibraryRoot, errors);
                    TryDeleteEmptyDirectory(legacyInner);
                }

                if (hasLegacyRoot)
                {
                    MergeDirectoryContents(new DirectoryInfo(legacyRoot), mediaLibraryRoot, errors);
                    TryDeleteEmptyDirectory(legacyRoot);
                }

                MoveStateEntries(mediaLibraryRoot, errors);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to migrate legacy layout under {Path}", outputParent.FullName);
                errors.Add(ex);
            }

            RewriteManifestPaths(legacyRoot, legacyInner, mediaLibraryRoot, errors);
        }

        /// <summary>
        /// Rewrites absolute paths in <c>jsonBackup.json</c> that still point at a legacy library location,
        /// but only where the file now exists at the new location.
        /// </summary>
        private static void RewriteManifestPaths(string legacyRoot, string legacyInner, DirectoryInfo mediaLibraryRoot, List<Exception> errors)
        {
            string manifestPath = Path.Combine(
                mediaLibraryRoot.FullName,
                Constants.RuntimeDirectories.StateDirectoryName,
                "jsonBackup.json");
            if (!File.Exists(manifestPath))
            {
                return;
            }

            char sep = Path.DirectorySeparatorChar;
            string innerPrefix = legacyInner + sep;
            string rootPrefix = legacyRoot + sep;
            string newPrefix = mediaLibraryRoot.FullName + sep;

            try
            {
                Dictionary<string, List<string>>? manifest =
                    System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(manifestPath));
                if (manifest == null)
                {
                    return;
                }

                int rewritten = 0;
                int missing = 0;
                foreach (List<string> paths in manifest.Values)
                {
                    for (int i = 0; i < paths.Count; i++)
                    {
                        string? candidate = null;
                        if (paths[i].StartsWith(innerPrefix, StringComparison.Ordinal))
                        {
                            candidate = newPrefix + paths[i].Substring(innerPrefix.Length);
                        }
                        else if (paths[i].StartsWith(rootPrefix, StringComparison.Ordinal))
                        {
                            candidate = newPrefix + paths[i].Substring(rootPrefix.Length);
                        }

                        if (candidate == null)
                        {
                            continue;
                        }

                        if (File.Exists(candidate))
                        {
                            paths[i] = candidate;
                            rewritten++;
                        }
                        else
                        {
                            missing++;
                        }
                    }
                }

                if (missing > 0)
                {
                    Log.Warning("{Count} manifest paths point at legacy locations whose files were not found at the new location; consider --repopulate-json.", missing);
                }

                if (rewritten == 0)
                {
                    return;
                }

                File.Copy(manifestPath, manifestPath + ".pre-migration.bak", true);
                File.WriteAllText(manifestPath, System.Text.Json.JsonSerializer.Serialize(manifest));
                Log.Information("Rewrote {Count} manifest paths to {New}", rewritten, newPrefix);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to rewrite manifest paths; run with --repopulate-json to rebuild it.");
                errors.Add(ex);
            }
        }

        /// <summary>
        /// Moves tool-state entries (logs, unzip scratch, manifest) from the library root into <c>_state/</c>.
        /// </summary>
        private static void MoveStateEntries(DirectoryInfo mediaLibraryRoot, List<Exception> errors)
        {
            DirectoryInfo state = Directory.CreateDirectory(
                Path.Combine(mediaLibraryRoot.FullName, Constants.RuntimeDirectories.StateDirectoryName));

            foreach (string name in StateEntryNames)
            {
                string source = Path.Combine(mediaLibraryRoot.FullName, name);
                string dest = Path.Combine(state.FullName, name);
                try
                {
                    if (Directory.Exists(source))
                    {
                        MergeDirectoryContents(new DirectoryInfo(source), Directory.CreateDirectory(dest), errors);
                        TryDeleteEmptyDirectory(source);
                    }
                    else if (File.Exists(source))
                    {
                        if (File.Exists(dest))
                        {
                            Log.Warning("Skipping state file {Path}; {Dest} already exists.", source, dest);
                            continue;
                        }

                        File.Move(source, dest);
                        Log.Information("Moved state file {From} -> {To}", source, dest);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to move state entry {Path}", source);
                    errors.Add(ex);
                }
            }
        }

        private static void MergeDirectoryContents(DirectoryInfo source, DirectoryInfo target, List<Exception> errors)
        {
            foreach (FileSystemInfo entry in source.EnumerateFileSystemInfos())
            {
                string destPath = Path.Combine(target.FullName, entry.Name);
                try
                {
                    if (entry is FileInfo file)
                    {
                        if (File.Exists(destPath))
                        {
                            Log.Warning("Skipping merge collision for file {Path}", destPath);
                            continue;
                        }

                        file.MoveTo(destPath);
                        Log.Information("Moved file {From} -> {To}", file.FullName, destPath);
                    }
                    else if (entry is DirectoryInfo directory)
                    {
                        if (Directory.Exists(destPath))
                        {
                            MergeDirectoryContents(directory, new DirectoryInfo(destPath), errors);
                            TryDeleteEmptyDirectory(directory.FullName);
                        }
                        else
                        {
                            directory.MoveTo(destPath);
                            Log.Information("Moved directory {From} -> {To}", directory.FullName, destPath);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to merge {Path} into {Target}", entry.FullName, destPath);
                    errors.Add(ex);
                }
            }
        }

        private static void TryDeleteEmptyDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                return;
            }

            var directory = new DirectoryInfo(path);
            if (directory.EnumerateFileSystemInfos().GetEnumerator().MoveNext())
            {
                Log.Warning("Legacy directory not empty after merge; leaving {Path}", path);
                return;
            }

            Directory.Delete(path);
            Log.Information("Removed empty legacy directory {Path}", path);
        }
    }
}
