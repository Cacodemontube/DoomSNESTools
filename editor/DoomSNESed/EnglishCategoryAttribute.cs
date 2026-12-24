using System.ComponentModel;
namespace DoomSNESed {
    // CategoryAttribute localizes standard names such as Behavior to the OS
    // language. These editor labels belong to the English application UI.
    public sealed class EnglishCategoryAttribute : CategoryAttribute {
        public EnglishCategoryAttribute(string name) : base(name) { }
        protected override string GetLocalizedString(string value) { return value; }
    }
}
