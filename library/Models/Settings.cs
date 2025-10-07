namespace Library.Models
{
    public class Settings
    {
        /// <summary>
        ///     Number of days before a pending request is expired due to inactivity
        /// </summary>
        public int ExpireDays { get; set; }

        /// <summary>
        ///     Number of days before an approved request is closed
        /// </summary>
        public int CloseDays { get; set; }

        /// <summary>
        ///     Maximum size of each file in a request
        /// </summary>
        public int MaxFileSize { get; set; }

        /// <summary>
        ///     Maximum number of files a user can attach to a single request
        /// </summary>
        public int MaxFilesPerRequest { get; set; }

        /// <summary>
        ///     Days before file is deleted from workflow server
        /// </summary>
        public int DelFromServer { get; set; }

        /// <summary>
        ///     Reminder email frequency in days
        /// </summary>
        public int ReminderEmailFreq { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Hour)
        /// </summary>
        public int ReminderTimeHour { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Minutes)
        /// </summary>
        public int ReminderTimeMinutes { get; set; }

        /// <summary>
        ///     AO Dropdown setting
        /// </summary>
        public int AODropdownType { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (AM/PM)
        /// </summary>
        public Noon ReminderTimeNoon { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Hour)
        /// </summary>
        public int FilesTimeHour { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Minutes)
        /// </summary>
        public int FilesTimeMinutes { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (AM/PM)
        /// </summary>
        public Noon FilesTimeNoon { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Hour)
        /// </summary>
        public int AdTimeHour { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (Minutes)
        /// </summary>
        public int AdTimeMinutes { get; set; }

        /// <summary>
        ///     Time of day the reminder email is sent (AM/PM)
        /// </summary>
        public Noon AdTimeNoon { get; set; }
        public int VIPAoTimeHour { get; set; }
        public int VIPAoTimeMinutes { get; set; }
        public Noon VIPAoTimeNoon { get; set; }
        public AODropdownType AODropdown { get; set; }
        public int VIPAoEmailFreq { get; set; }
        public AOListMode AOList { get; set; }
        public int AOListMode { get; set; }
        public bool ExpireDaysCheck { get; set; }
        public bool CloseDaysCheck { get; set; }
        public bool MaxFileSizeCheck { get; set; }
        public bool MaxFilePerRequestCheck { get; set; }
        public bool DelFromServerCheck { get; set; }
        public bool ReminderEmailFreqCheck { get; set; }
        public bool ReminderEmailTimeCheck { get; set; }
        public bool AoEmailFreqCheck { get; set; }
        public bool AoEmailTimeCheck { get; set; }
        public bool FileTimeCheck { get; set; }
        public bool AdTimeCheck { get; set; }
        public bool AoDropDownCheck { get; set; }
        public bool AoFilterCheck { get; set; }
        public int Encryption { get; set; }
    }
}