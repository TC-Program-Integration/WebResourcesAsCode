using System;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using XrmToolBox.Extensibility.Interfaces;

internal static class SideBySide
{
    [STAThread]
    private static int Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var plugins = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
        try
        {
            var original = Assembly.LoadFrom(Path.Combine(plugins, "MscrmTools.WebresourcesManager.dll"));
            var current = Assembly.LoadFrom(Path.Combine(plugins, "WebResourcesAsCode.dll"));
            if (current.GetReferencedAssemblies().Any(a => a.Name.StartsWith("SharpVectors")
                || a.Name == "Yahoo.Yui.Compressor" || a.Name == "EcmaScript.NET"))
                throw new Exception("Unexpected external dependency in shipping assembly");
            using (var catalog = new AggregateCatalog(new AssemblyCatalog(original), new AssemblyCatalog(current)))
            using (var container = new CompositionContainer(catalog))
            {
                var exports = container.GetExports<IXrmToolBoxPlugin, System.Collections.Generic.IDictionary<string, object>>().ToList();
                foreach (var item in exports) Console.WriteLine(item.Metadata["Name"]);
                if (exports.Count != 2 || exports.Select(e => e.Metadata["Name"]).Distinct().Count() != 2)
                    throw new Exception("Expected two different plugin identities");
                var tool = exports.Single(e => (string)e.Metadata["Name"] == "Web Resources as Code");
                if ((string)tool.Metadata["CliCommandName"] != "web-resources-as-code")
                    throw new Exception("Unexpected CLI identity");
                foreach (var size in new[] { 32, 80 })
                {
                    using (var data = new MemoryStream(Convert.FromBase64String((string)tool.Metadata[size == 32 ? "SmallImageBase64" : "BigImageBase64"])))
                    using (var image = System.Drawing.Image.FromStream(data))
                        if (image.Width != size || image.Height != size) throw new Exception("Wrong image size");
                }
                using (var first = (Control)exports.Single(e => e != tool).Value.GetControl())
                using (var second = (Control)tool.Value.GetControl())
                {
                    if (first.GetType().Assembly != original || second.GetType().Assembly != current)
                        throw new Exception("Unexpected plugin assembly");
                    Console.WriteLine("PASS: both controls opened in the same process.");
                }
            }
            return 0;
        }
        catch (ReflectionTypeLoadException error)
        {
            foreach (var issue in error.LoaderExceptions.Select(e => e.Message).Distinct()) Console.Error.WriteLine(issue);
            return 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.GetBaseException());
            return 1;
        }
    }
}
