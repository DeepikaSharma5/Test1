namespace KIPFileDecryption.Models
{
    public class AppSettingData
    {
        public int ExpireDays { get; set; }
        public int CloseDays { get; set; }
        public int MaxFileSize { get; set; }
        public int MaxFilesPerRequest { get; set; }
        public int DelFromServer { get; set; }
        public int ReminderEmailFreq { get; set; }
        public int ReminderTimeHour { get; set; }
        public int ReminderTimeMinutes { get; set; }
        public int ReminderTimeNoon { get; set; }
        public int AODropdown { get; set; }
        public int Encryption { get; set; }
    }
}