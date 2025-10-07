namespace KIPFileDecryption.Interface
{
    public interface IPagination
    {
        void SetCurrentPage(int selectedPage);

        void UpdateTable();
    }
}