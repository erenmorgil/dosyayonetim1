namespace DosyaYonetimPortali.Helpers;

/// <summary>
/// Etkinlik günlüğünde saklanan işlem kodları ve ekranda gösterilecek Türkçe karşılıkları.
/// </summary>
public static class ActivityActions
{
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string Register = "Register";
    public const string ProfileUpdated = "ProfileUpdated";
    public const string PasswordChanged = "PasswordChanged";

    public const string FolderCreated = "FolderCreated";
    public const string FolderRenamed = "FolderRenamed";
    public const string FolderDeleted = "FolderDeleted";

    public const string FileUploaded = "FileUploaded";
    public const string FileDownloaded = "FileDownloaded";
    public const string FileUpdated = "FileUpdated";
    public const string FileDeleted = "FileDeleted";
    public const string FileRestored = "FileRestored";
    public const string FilePurged = "FilePurged";
    public const string FileShared = "FileShared";
    public const string FileUnshared = "FileUnshared";

    public const string UserCreated = "UserCreated";
    public const string UserUpdated = "UserUpdated";
    public const string UserActivated = "UserActivated";
    public const string UserDeactivated = "UserDeactivated";

    public const string RoleCreated = "RoleCreated";
    public const string RoleUpdated = "RoleUpdated";
    public const string RoleDeleted = "RoleDeleted";
    public const string UserRolesUpdated = "UserRolesUpdated";

    public const string CategoryCreated = "CategoryCreated";
    public const string CategoryUpdated = "CategoryUpdated";
    public const string CategoryDeleted = "CategoryDeleted";

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [Login] = "Giriş",
        [Logout] = "Çıkış",
        [Register] = "Yeni üyelik",
        [ProfileUpdated] = "Profil güncelleme",
        [PasswordChanged] = "Şifre değiştirme",
        [FolderCreated] = "Klasör oluşturma",
        [FolderRenamed] = "Klasör yeniden adlandırma",
        [FolderDeleted] = "Klasör silme",
        [FileUploaded] = "Dosya yükleme",
        [FileDownloaded] = "Dosya indirme",
        [FileUpdated] = "Dosya düzenleme",
        [FileDeleted] = "Çöp kutusuna taşıma",
        [FileRestored] = "Geri yükleme",
        [FilePurged] = "Kalıcı silme",
        [FileShared] = "Dosya paylaşma",
        [FileUnshared] = "Paylaşımı kaldırma",
        [UserCreated] = "Kullanıcı ekleme",
        [UserUpdated] = "Kullanıcı güncelleme",
        [UserActivated] = "Hesap aktifleştirme",
        [UserDeactivated] = "Hesap pasife alma",
        [RoleCreated] = "Rol oluşturma",
        [RoleUpdated] = "Rol güncelleme",
        [RoleDeleted] = "Rol silme",
        [UserRolesUpdated] = "Yetki güncelleme",
        [CategoryCreated] = "Kategori ekleme",
        [CategoryUpdated] = "Kategori güncelleme",
        [CategoryDeleted] = "Kategori silme"
    };

    public static string Label(string action) => Labels.TryGetValue(action, out var text) ? text : action;

    /// <summary>Etiketin rengi: olumlu / bilgi / dikkat.</summary>
    public static string Css(string action) => action switch
    {
        Login or Register or FileRestored or UserActivated => "chip-ok",
        FileUploaded or FileShared or UserCreated or CategoryCreated or FolderCreated or RoleCreated or UserRolesUpdated => "chip-info",
        FileDeleted or FilePurged or FolderDeleted or FileUnshared or UserDeactivated or CategoryDeleted or RoleDeleted => "chip-warn",
        _ => string.Empty
    };
}
