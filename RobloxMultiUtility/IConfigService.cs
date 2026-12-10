namespace RobloxMultiUtility
{
    public interface IConfigService
    {
        AppSettings Load();
        void Save(AppSettings settings);
    }
}
