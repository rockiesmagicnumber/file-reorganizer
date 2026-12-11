// <copyright file="DirectoryManager.cs" company="SokkaCorp">
// Copyright (c) SokkaCorp. All rights reserved.
// </copyright>

namespace SokkaCorp.MediaLibraryOrganizer.Lib
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Serilog;

    /// <summary>
    /// Manages directory and file system operations for media organization.
    /// </summary>
    public class DirectoryManager
    {
        private readonly DirectoryInfo originalSourceDirectory;
        private readonly DirectoryInfo outputDirectory;
        private readonly List<Exception> errors;

        /// <summary>
        /// Initializes a new instance of the <see cref="DirectoryManager"/> class.
        /// </summary>
        /// <param name="sourceDirectory">The original source directory.</param>
        /// <param name="outputDirectory">The media library root, <c>{output}/SokkaCorp/MediaLibrary</c>, holding <c>Processed/</c>, <c>Errors/</c>, <c>Duplicates/</c>, <c>Logs/</c>, etc.</param>
        /// <param name="errors">The list to collect errors.</param>
        public DirectoryManager(DirectoryInfo sourceDirectory, DirectoryInfo outputDirectory, List<Exception> errors)
        {
            this.originalSourceDirectory = sourceDirectory;
            this.outputDirectory = outputDirectory;
            this.errors = errors;
        }

        /// <summary>
        /// Gets the original source directory.
        /// </summary>
        public DirectoryInfo OriginalSourceDirectory => this.originalSourceDirectory;

        /// <summary>
        /// Gets the media library root directory (<c>MediaLibrary</c> folder).
        /// </summary>
        public DirectoryInfo OutputDirectory => this.outputDirectory;

        /// <summary>
        /// Gets <c>{output}/SokkaCorp/MediaLibrary</c> (Processed, logs, manifest, errors, duplicates, unzip scratch).
        /// </summary>
        /// <returns>Media library workspace directory.</returns>
        public DirectoryInfo GetSokkaCorpDirectory()
        {
            return Directory.CreateDirectory(this.outputDirectory.FullName);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/_state</c> (logs, manifest, unzip scratch).
        /// </summary>
        /// <returns>Tool state directory.</returns>
        public DirectoryInfo GetStateDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.StateDirectoryName);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Processed</c>.
        /// </summary>
        /// <returns>Processed root.</returns>
        public DirectoryInfo GetProcessedRootDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.ProcessedDirectoryName);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Duplicates</c> for quarantined duplicate sources.
        /// </summary>
        /// <returns>Duplicates directory.</returns>
        public DirectoryInfo GetDuplicatesDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.DuplicatesDirectoryName);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/_state/Unzipped</c> (short-lived ZIP extraction scratch).
        /// </summary>
        /// <returns>The DirectoryInfo for the unzipped files directory.</returns>
        public DirectoryInfo GetUnzippedDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.StateDirectoryName, Constants.RuntimeDirectories.UnzippedDirectoryName);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Errors/Misc</c>.
        /// </summary>
        /// <returns>The DirectoryInfo for the miscellaneous error directory.</returns>
        public DirectoryInfo GetErrorMiscDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.ErrorDirectoryName, Constants.FolderCategories.MiscFolder);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Errors/Photos</c>.
        /// </summary>
        /// <returns>The DirectoryInfo for the error photos directory.</returns>
        public DirectoryInfo GetErrorPhotoDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.ErrorDirectoryName, Constants.FolderCategories.PhotoFolder);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Errors/Videos</c>.
        /// </summary>
        /// <returns>The DirectoryInfo for the error videos directory.</returns>
        public DirectoryInfo GetErrorVideoDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.ErrorDirectoryName, Constants.FolderCategories.VideoFolder);
        }

        /// <summary>
        /// Gets <c>{MediaLibrary}/Errors/Music</c>.
        /// </summary>
        /// <returns>The DirectoryInfo for the error music directory.</returns>
        public DirectoryInfo GetErrorMusicDirectory()
        {
            return this.GetUnderSokkaCorp(Constants.RuntimeDirectories.ErrorDirectoryName, Constants.FolderCategories.MusicFolder);
        }

        /// <summary>
        /// Gets the processed music directory within the output directory.
        /// </summary>
        /// <returns>The DirectoryInfo for the processed music directory.</returns>
        public DirectoryInfo GetProcessedMusicDirectory()
        {
            string musicPath = Path.Combine(this.GetProcessedRootDirectory().FullName, Constants.FolderCategories.MusicFolder);
            return Directory.CreateDirectory(musicPath);
        }

        /// <summary>
        /// Gets a photo directory path based on the provided date and time.
        /// </summary>
        /// <param name="dt">The date and time to create the directory structure.</param>
        /// <returns>The directory info for the photo files location.</returns>
        public DirectoryInfo GetPhotoDirectoryFromDateTime(DateTime dt)
        {
            string destDir = Path.Combine(
                this.GetProcessedRootDirectory().FullName,
                Constants.FolderCategories.PhotoFolder,
                dt.Year.ToString("0000"),
                dt.Month.ToString("00"),
                dt.Day.ToString("00"));
            return Directory.CreateDirectory(destDir);
        }

        /// <summary>
        /// Gets a video directory path based on the provided date and time.
        /// </summary>
        /// <param name="dt">The date and time to create the directory structure.</param>
        /// <returns>The directory info for the video files location.</returns>
        public DirectoryInfo GetVideoDirectoryFromDateTime(DateTime dt)
        {
            string destDir = Path.Combine(
                this.GetProcessedRootDirectory().FullName,
                Constants.FolderCategories.VideoFolder,
                dt.Year.ToString("0000"),
                dt.Month.ToString("00"),
                dt.Day.ToString("00"));
            return Directory.CreateDirectory(destDir);
        }

        /// <summary>
        /// Gets a misc directory path based on the provided date and time.
        /// </summary>
        /// <param name="dt">The date and time to create the directory structure.</param>
        /// <returns>The directory info for the misc files location.</returns>
        public DirectoryInfo GetMiscDirectoryFromDateTime(DateTime dt)
        {
            string destDir = Path.Combine(
                this.GetProcessedRootDirectory().FullName,
                Constants.FolderCategories.MiscFolder,
                dt.Year.ToString("0000"),
                dt.Month.ToString("00"),
                dt.Day.ToString("00"));
            return Directory.CreateDirectory(destDir);
        }

        /// <summary>
        /// Deletes the unzip scratch tree (<c>{MediaLibrary}/_state/Unzipped</c>) after files have been organized.
        /// </summary>
        public void CleanupUnzippedScratch()
        {
            Log.Information("Cleaning up unzip scratch directory.");
            DirectoryInfo unzippedDir = this.GetUnzippedDirectory();
            if (!unzippedDir.Exists)
            {
                return;
            }

            try
            {
                Log.Information("Deleting unzipped directory: {Path}", unzippedDir.FullName);
                Directory.Delete(unzippedDir.FullName, true);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error deleting unzipped directory {Path}", unzippedDir.FullName);
                this.errors.Add(ex);
            }
        }

        /// <summary>
        /// Resolves a directory under <c>{MediaLibrary}</c>.
        /// </summary>
        /// <param name="segments">Path segments after SokkaCorp.</param>
        /// <returns>Created directory.</returns>
        private DirectoryInfo GetUnderSokkaCorp(params string[] segments)
        {
            string path = this.GetSokkaCorpDirectory().FullName;
            foreach (string segment in segments)
            {
                path = Path.Combine(path, segment);
            }

            return Directory.CreateDirectory(path);
        }
    }
}
