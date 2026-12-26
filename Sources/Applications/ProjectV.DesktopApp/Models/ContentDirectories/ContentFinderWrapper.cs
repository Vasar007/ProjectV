using System.Collections.Generic;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.CommonFSharp;
using ProjectV.ContentDirectories;

namespace ProjectV.DesktopApp.Models.ContentDirectories
{
    internal sealed class ContentFinderWrapper
    {
        public ContentFinderWrapper()
        {
        }

        public async Task<ContentDirectoryInfo> GetAllDirectoryContentAsync(
            string directoryPath, ContentTypeToFind contentType)
        {
            directoryPath.ThrowIfNullOrWhiteSpace(nameof(directoryPath));

            // The content finder opens the folder before it returns its task.
            // On the UI thread, a slow disk or a network folder would freeze the window.
            // TODO: get paging info parameters from View.
            IReadOnlyDictionary<string, IReadOnlyList<string>> result = await Task
                .Run(() => ContentFinder.FindContentForDirWithPagingAsync(
                    directoryName: directoryPath,
                    contentType: contentType.ConvertToLibraryEnum(),
                    pagingInfo: FSharpHelper.CreateOption(new ContentModels.PagingInfo(0, 10))
                ))
                .ConfigureAwait(false);

            return new ContentDirectoryInfo(directoryPath, contentType, result);
        }
    }
}
