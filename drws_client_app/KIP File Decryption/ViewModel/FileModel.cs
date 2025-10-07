using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Library;
using Library.Models;
using log4net;

namespace KIPFileDecryption.ViewModel
{
    public class FileModel
    {
        public bool IsSelected { get; set; }
        public int SequenceId { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string PathAndName { get; set; }
        public double FileSize { get; set; } //in MB
        public string NameType => Name + Type;
    }


    public static class FileModelExtensions
    {

        public static ObservableCollection<FileModel> ConvertToFileModels(this IEnumerable<MetaData> metaDatas)
        {
            if (metaDatas == null)
            {
                return new ObservableCollection<FileModel>();
            }

            var result = new List<FileModel>();
            try
            {
                var sequenceId = 1;

                result = metaDatas.Select(file => new FileModel
                    {
                        IsSelected = false,
                        SequenceId = sequenceId++,
                        Name = FileHelper.GetFileExtensionAndName(file.Name).Item1,
                        Type = FileHelper.GetFileExtensionAndName(file.Name).Item2,
                        FileSize = file.Size
                    })
                    .ToList();
            }
            catch (Exception e)
            {
                var Log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
                Log.Error(e.Message);
            }
            
            return new ObservableCollection<FileModel>(result);
        }

        public static List<FileObject> ConvertToFileObjects(this IEnumerable<FileModel> files)
        {
            var result = files.Select(file => new FileObject()
            {
                Name = file.Name,
                Type = file.Type,
                PathAndName = file.PathAndName,
                Size = file.FileSize
            }).ToList();

            return result;
        }
    }
}