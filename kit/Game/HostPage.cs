namespace CasperSettings
{
    /// <summary>The window's own settings. Only the host copy uses it, so it is read when a copy first becomes host.</summary>
    internal static class HostPage
    {
        public const string Id = "casper/mod-settings-window", OpenKey = "open";
        private static SettingsPage s_page;
        private static PageView s_view, s_narrow;

        public static SettingsPage Page
        {
            get
            {
                if (s_page != null) return s_page;
                s_page = new SettingsPage(Id, "This window", "Casper", "", ModSettings.ValuesPath(Id));
                s_page.Tab("General").Heading("Hotkey").Hotkey(OpenKey, "Open Mod Settings", "Ctrl+F11", "Opens and closes this window.");
                return s_page;
            }
        }

        public static Copy.Entry Entry
        {
            get
            {
                s_view = s_view ?? new PageView(Page);
                s_narrow = s_narrow ?? new PageView(Page, true);
                return new Copy.Entry
                {
                    Id = Id, Name = Page.ModName, Author = Page.Author, Version = "",
                    Draw = s_view.Draw, DrawFlat = s_narrow.DrawFlat, Search = () => Page.SearchText,
                };
            }
        }
    }
}
