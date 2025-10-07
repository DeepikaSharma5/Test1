using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Library;

namespace KIPFileDecryption.Converters
{
    internal class StatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Status sv = (Status)value;
            switch (sv)
            {
                case Status.Approved:
                    return Brushes.Green;

                case Status.Rejected:
                    return Brushes.Red;

                case Status.Pending:
                    return Brushes.Orange;

                case Status.Expired:
                    return Brushes.DarkGray;

                default:
                    return Brushes.Black;
            }
        }

        public object ConvertBack(object value,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}