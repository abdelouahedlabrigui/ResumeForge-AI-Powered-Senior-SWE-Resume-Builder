namespace JobDeconstructor.Models
{
    public class JobDescriptionTranslationRequest
    {
        public string Text { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = "auto";
    }
}
