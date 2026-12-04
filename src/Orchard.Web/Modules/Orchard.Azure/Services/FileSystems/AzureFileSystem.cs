using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Orchard.FileSystems.Media;

namespace Orchard.Azure.Services.FileSystems
{

    public class AzureFileSystem
    {

        public const string FolderEntry = "$$$ORCHARD$$$.$$$";

        private readonly bool _isPrivate;
        private readonly IMimeTypeProvider _mimeTypeProvider;

        protected string _root;
        protected string _absoluteRoot;
        protected string _publicHostName;

        private BlobServiceClient _blobClient;
        private BlobContainerClient _container;

        public string StorageConnectionString
        {
            get;
            protected set;
        }

        public string ContainerName
        {
            get;
            protected set;
        }

        public BlobServiceClient BlobClient
        {
            get
            {
                EnsureInitialized();
                return _blobClient;
            }
        }

        public BlobContainerClient Container
        {
            get
            {
                EnsureInitialized();
                return _container;
            }
        }

        public AzureFileSystem(string storageConnectionString, string containerName, string root, bool isPrivate, IMimeTypeProvider mimeTypeProvider, string publicHostName = null)
        {
            _isPrivate = isPrivate;
            _mimeTypeProvider = mimeTypeProvider;
            StorageConnectionString = storageConnectionString;
            ContainerName = containerName;
            _root = string.IsNullOrEmpty(root) ? "" : root + "/";
            _publicHostName = publicHostName;
        }

        protected void EnsureInitialized()
        {
            if (_blobClient != null)
            {
                return;
            }

            var blobClient = new BlobServiceClient(StorageConnectionString);

            // Get and create the container if it does not exist
            // The container is named with DNS naming restrictions (i.e. all lower case)
            var container = blobClient.GetBlobContainerClient(ContainerName);

            ////Set the default service version to the current version "2015-12-11" so that newer features and optimizations are enabled on the images and videos stored in the blob storage.
            var properties = blobClient.GetProperties().Value;
            if (properties.DefaultServiceVersion == null)
            {
                properties.DefaultServiceVersion = "2015-12-11";
                blobClient.SetProperties(properties);
            }

            container.CreateIfNotExists(_isPrivate ? PublicAccessType.None : PublicAccessType.Blob);

            _absoluteRoot = Combine(Combine(blobClient.Uri.AbsoluteUri, ContainerName), _root);
            _container = container;
            _blobClient = blobClient;
        }

        private static string ConvertToRelativeUriPath(string path)
        {
            var newPath = path.Replace(@"\", "/");

            if (newPath.StartsWith("/", StringComparison.OrdinalIgnoreCase) || newPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || newPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Path must be relative");
            }

            return newPath;
        }

        private static string GetFolderName(string path) => path.Substring(path.LastIndexOf('/') + 1);

        public string Combine(string path1, string path2)
        {
            if (path1 == null)
            {
                throw new ArgumentNullException("path1");
            }

            if (path2 == null)
            {
                throw new ArgumentNullException("path2");
            }

            if (string.IsNullOrEmpty(path2))
            {
                return path1;
            }

            if (string.IsNullOrEmpty(path1))
            {
                return path2;
            }

            if (path2.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path2.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return path2;
            }

            return (path1.TrimEnd('/') + '/' + path2.TrimStart('/'));
        }

        public IStorageFile GetFile(string path)
        {

            path = ConvertToRelativeUriPath(path);

            Container.EnsureBlobExists(string.Concat(_root, path));
            return CreateFileStorage(string.Concat(_root, path), null);
        }

        public bool FileExists(string path)
        {
            return Container.BlobExists(string.Concat(_root, path));
        }

        public bool FolderExists(string path)
        {
            return Container.DirectoryExists(string.Concat(_root, path));
        }

        public IEnumerable<IStorageFile> ListFiles(string path)
        {

            path = path ?? string.Empty;
            path = ConvertToRelativeUriPath(path);

            var prefix = CloudBlobContainerExtensions.ToDirectoryPrefix(Combine(_root, path));

            return Container.GetBlobsByHierarchy(delimiter: "/", prefix: prefix)
                .Where(item => item.IsBlob && !item.Blob.Name.EndsWith(FolderEntry, StringComparison.Ordinal))
                .Select(item => CreateFileStorage(item.Blob.Name, item.Blob.Properties.ContentLength))
                .ToArray();
        }

        public IEnumerable<IStorageFolder> ListFolders(string path)
        {

            path = path ?? string.Empty;
            path = ConvertToRelativeUriPath(path);

            // return root folders
            if (string.Concat(_root, path) == string.Empty)
            {
                return ListSubFolders(string.Empty);
            }

            if (!Container.DirectoryExists(string.Concat(_root, path)))
            {
                try
                {
                    CreateFolder(path);
                }
                catch (Exception ex)
                {
                    throw new ArgumentException(string.Format("The folder could not be created at path: {0}. {1}",
                                                                path, ex));
                }
            }

            return ListSubFolders(CloudBlobContainerExtensions.ToDirectoryPrefix(string.Concat(_root, path)));
        }

        private List<IStorageFolder> ListSubFolders(string prefix)
        {
            return Container.GetBlobsByHierarchy(delimiter: "/", prefix: prefix)
                .Where(item => item.IsPrefix)
                .Select<BlobHierarchyItem, IStorageFolder>(item => new AzureBlobFolderStorage(Container, item.Prefix, _root))
                .ToList();
        }

        public bool TryCreateFolder(string path)
        {
            try
            {
                if (!Container.DirectoryExists(string.Concat(_root, path)))
                {
                    CreateFolder(path);
                    return true;
                }

                // return false to be consistent with FileSystemProvider's implementation
                return false;
            }
            catch
            {
                return false;
            }
        }

        public void CreateFolder(string path)
        {
            path = ConvertToRelativeUriPath(path);

            if (FileSystemStorageProvider.FolderNameContainsInvalidCharacters(GetFolderName(path)))
            {
                throw new InvalidNameCharacterException("The directory name contains invalid character(s)");
            }

            Container.EnsureDirectoryDoesNotExist(string.Concat(_root, path));

            // Creating a virtually hidden file to make the directory an existing concept
            CreateFile(Combine(path, FolderEntry));

            int lastIndex;
            while ((lastIndex = path.LastIndexOf('/')) > 0)
            {
                path = path.Substring(0, lastIndex);
                if (!Container.DirectoryExists(string.Concat(_root, path)))
                {
                    CreateFile(Combine(path, FolderEntry));
                }
            }
        }

        public void DeleteFolder(string path)
        {
            path = ConvertToRelativeUriPath(path);

            Container.EnsureDirectoryExists(string.Concat(_root, path));

            // Blob storage has no directories: deleting all the blobs below the prefix deletes the whole hierarchy.
            var prefix = CloudBlobContainerExtensions.ToDirectoryPrefix(string.Concat(_root, path));
            foreach (var blob in Container.GetBlobs(prefix: prefix).ToList())
            {
                Container.GetBlobClient(blob.Name).DeleteIfExists();
            }
        }

        public void RenameFolder(string path, string newPath)
        {
            path = ConvertToRelativeUriPath(path);
            newPath = ConvertToRelativeUriPath(newPath);

            if (FileSystemStorageProvider.FolderNameContainsInvalidCharacters(GetFolderName(newPath.TrimEnd('/'))))
            {
                throw new InvalidNameCharacterException("The new directory name contains invalid character(s)");
            }

            // Workaround for https://github.com/Azure/azure-storage-net/issues/892.
            // Renaming a folder by only changing the casing corrupts all the files in the folder.
            if (path.Equals(newPath, StringComparison.OrdinalIgnoreCase))
            {
                var tempPath = Guid.NewGuid().ToString() + "/";

                RenameFolder(path, tempPath);

                path = tempPath;
            }

            if (!path.EndsWith("/"))
                path += "/";

            if (!newPath.EndsWith("/"))
                newPath += "/";

            // Moves every blob of the hierarchy (files of the sub folders included).
            var prefix = _root + path;
            foreach (var blob in Container.GetBlobs(prefix: prefix).ToList())
            {
                var relativeName = blob.Name.Substring(prefix.Length);
                RenameFile(string.Concat(path, relativeName), string.Concat(newPath, relativeName));
            }
        }

        public void DeleteFile(string path)
        {
            path = ConvertToRelativeUriPath(path);

            Container.EnsureBlobExists(Combine(_root, path));
            var blob = Container.GetBlobClient(Combine(_root, path));
            blob.DeleteIfExists();
        }

        public void RenameFile(string path, string newPath)
        {
            path = ConvertToRelativeUriPath(path);
            newPath = ConvertToRelativeUriPath(newPath);

            if (FileSystemStorageProvider.FileNameContainsInvalidCharacters(Path.GetFileName(newPath)))
            {
                throw new InvalidNameCharacterException("The new file name contains invalid character(s)");
            }

            Container.EnsureBlobExists(string.Concat(_root, path));
            Container.EnsureBlobDoesNotExist(string.Concat(_root, newPath));

            var blob = Container.GetBlobClient(string.Concat(_root, path));
            var newBlob = Container.GetBlobClient(string.Concat(_root, newPath));
            newBlob.StartCopyFromUri(blob.Uri).WaitForCompletion();
            blob.Delete();
        }

        public void CopyFile(string path, string newPath)
        {
            path = ConvertToRelativeUriPath(path);
            newPath = ConvertToRelativeUriPath(newPath);

            Container.EnsureBlobExists(string.Concat(_root, path));
            Container.EnsureBlobDoesNotExist(string.Concat(_root, newPath));

            var blob = Container.GetBlobClient(string.Concat(_root, path));
            var newBlob = Container.GetBlobClient(string.Concat(_root, newPath));
            newBlob.StartCopyFromUri(blob.Uri).WaitForCompletion();
        }

        public IStorageFile CreateFile(string path)
        {
            path = ConvertToRelativeUriPath(path);

            if (FileSystemStorageProvider.FileNameContainsInvalidCharacters(Path.GetFileName(path)))
            {
                throw new InvalidNameCharacterException("The file name contains invalid character(s)");
            }

            if (Container.BlobExists(string.Concat(_root, path)))
            {
                throw new ArgumentException("File " + path + " already exists");
            }

            // create all folder entries in the hierarchy
            int lastIndex;
            var localPath = path;
            while ((lastIndex = localPath.LastIndexOf('/')) > 0)
            {
                localPath = localPath.Substring(0, lastIndex);
                var folder = Container.GetBlobClient(string.Concat(_root, Combine(localPath, FolderEntry)));
                folder.Upload(new MemoryStream(new byte[0]), overwrite: true);
            }

            var name = string.Concat(_root, path);
            var file = CreateFileStorage(name, 0);
            file.UploadEmpty();
            return file;
        }

        public string GetPublicUrl(string path)
        {
            path = ConvertToRelativeUriPath(path);
            var uriBuilder = new UriBuilder(Container.GetBlobClient(string.Concat(_root, path)).Uri);
            if (!string.IsNullOrEmpty(_publicHostName)) uriBuilder.Host = _publicHostName;
            return uriBuilder.Uri.ToString();
        }

        private AzureBlobFileStorage CreateFileStorage(string blobName, long? size)
        {
            var contentType = _mimeTypeProvider.GetMimeType(blobName);
            return new AzureBlobFileStorage(Container.GetBlockBlobClient(blobName), _root, string.IsNullOrWhiteSpace(contentType) ? null : contentType, size);
        }

        private class AzureBlobFileStorage : IStorageFile
        {
            private readonly BlockBlobClient _blob;
            private readonly string _root;
            private readonly string _contentType;
            private long? _size;

            public AzureBlobFileStorage(BlockBlobClient blob, string root, string contentType, long? size)
            {
                _blob = blob;
                _root = root;
                _contentType = contentType;
                _size = size;
            }

            public string GetPath()
            {
                return _blob.Name.Substring(_root.Length).Trim('/');
            }

            public string GetName()
            {
                return Path.GetFileName(GetPath());
            }

            public long GetSize()
            {
                if (_size == null)
                {
                    _size = _blob.GetProperties().Value.ContentLength;
                }

                return _size.Value;
            }

            public DateTime GetLastUpdated()
            {
                return _blob.GetProperties().Value.LastModified.DateTime;
            }

            public string GetFileType()
            {
                return Path.GetExtension(GetPath());
            }

            public Stream OpenRead()
            {
                return _blob.OpenRead();
            }

            public Stream OpenWrite()
            {
                _size = null;
                return _blob.OpenWrite(true, new BlockBlobOpenWriteOptions
                {
                    HttpHeaders = _contentType == null ? null : new BlobHttpHeaders { ContentType = _contentType }
                });
            }

            public Stream CreateFile()
            {
                // as opposed to the File System implementation, if nothing is done on the stream
                // the file will be emptied, because Azure doesn't implement FileMode.Truncate
                _blob.DeleteIfExists();
                UploadEmpty();
                return OpenWrite();
            }

            public void UploadEmpty()
            {
                _blob.Upload(new MemoryStream(new byte[0]), new BlobUploadOptions
                {
                    HttpHeaders = _contentType == null ? null : new BlobHttpHeaders { ContentType = _contentType }
                });
                _size = 0;
            }
        }

        private class AzureBlobFolderStorage : IStorageFolder
        {
            private readonly BlobContainerClient _container;
            private readonly string _prefix;
            private readonly string _root;

            /// <param name="prefix">The blob name prefix of the folder, ending with "/".</param>
            public AzureBlobFolderStorage(BlobContainerClient container, string prefix, string root)
            {
                _container = container;
                _prefix = prefix;
                _root = root;
            }

            public string GetName() => GetFolderName(GetPath());

            public string GetPath()
            {
                return _prefix.Substring(Math.Min(_root.Length, _prefix.Length)).Trim('/');
            }

            public long GetSize()
            {
                return _container.GetBlobs(prefix: _prefix).Sum(blob => blob.Properties.ContentLength ?? 0);
            }

            public DateTime GetLastUpdated()
            {
                return DateTime.MinValue;
            }

            public IStorageFolder GetParent()
            {
                var trimmed = _prefix.TrimEnd('/');
                var lastIndex = trimmed.LastIndexOf('/');
                if (lastIndex >= 0)
                {
                    return new AzureBlobFolderStorage(_container, trimmed.Substring(0, lastIndex + 1), _root);
                }

                // Top level folders have the container as parent, like the root directory of the previous storage SDK.
                if (trimmed.Length > 0)
                {
                    return new AzureBlobFolderStorage(_container, string.Empty, _root);
                }

                throw new ArgumentException("Directory " + _container.Uri + "/" + _prefix + " does not have a parent directory");
            }
        }
    }
}
