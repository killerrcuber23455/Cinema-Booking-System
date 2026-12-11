// checks many poster files at once for the admin film import with Parallel.ForEach, card 500 (owner: irwin)
// a poster must exist, be a real JPG or PNG and be at most 5 MB. the rules for one file come from PosterImport.Check,
// and this class also reads the first bytes so a renamed text file is not taken for a picture
// the pseudocode and complexity are in docs/design/poster-check.md. no List or other .NET collection is used
using System;
using System.IO;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public static class PosterCheck
    {
        public const string NOT_PICTURE_TEXT = "The file is not a real JPG or PNG picture";

        // checks one poster file. gives back "" when it is good, otherwise the reason
        public static string CheckOne(string? path)
        {
            // not written yet (red)
            throw new NotImplementedException();
        }

        // checks every file, one after the other. results[i] is the answer for paths[i]
        public static string[] CheckAllOneByOne(string[] paths)
        {
            throw new NotImplementedException();
        }

        // checks every file at the same time with Parallel.ForEach. results[i] is the answer for paths[i]
        // each thread only writes its own index, so no lock is needed and the order is the order of the files
        public static string[] CheckAllParallel(string[] paths)
        {
            throw new NotImplementedException();
        }

        // every problem together, one line each as "file name: reason", in the order of the files
        // gives back "" when every poster is good
        public static string Report(string[] paths, string[] results)
        {
            throw new NotImplementedException();
        }

    }
}
