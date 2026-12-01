namespace SapphTools.ConsoleRendering;

[AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
internal class InfoStringAttribute(params string[] infoStrings) : Attribute {
    public string[] InfoStrings = infoStrings;
}
