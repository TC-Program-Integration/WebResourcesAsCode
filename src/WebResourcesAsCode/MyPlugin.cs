using System.ComponentModel.Composition;
using XrmToolBox.Extensibility;
using XrmToolBox.Extensibility.Interfaces;

namespace WebResourcesAsCode
{
    // Do not forget to update version number and author (company attribute) in AssemblyInfo.cs class
    // To generate Base64 string for Images below, you can use https://www.base64-image.de/
    [Export(typeof(IXrmToolBoxPlugin)),
        ExportMetadata("Name", "Web Resources as Code"),
        ExportMetadata("Description", "Link Dataverse web resources to local files, compare changes and push to development and test environments."),
        // Please specify the base64 content of a 32x32 pixels image
        ExportMetadata("SmallImageBase64", "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAKYSURBVFhH1Vc9aBRBFJ4yZUrLlClTprQUq5TpTJUdBTE2cmBzRSBYWRjYRjgsVLC5RjwbOWwM2CgiBBuv0hQKh+ZmJ3t/I9/bndu9tzN3t3d7hQ8+dpmf97733sybGSH+K7llNoSM9kWgXgoZtUUQnQkZmfTbpvagdyDudTf51NXk8O92YlRpMrgYmkKqXa6qnMATGYUO5WXQJAdKy53ejpCq41C4DLrittrjJvyCweXCvSB6NW6qKInnazCeYmYkKOeVhd0DpclJp8ioYQfuhbGpUo5e9fNEPnHTaegzpvXXA0LRg/I4eBabxofhdHshFbRvswGWACZDrj3QpvN7bGrNPrXjnxvywUkgiC4y40nupxaeJbB5X5v9pzG13XgSExEA/9yQD04CREJfTwigfLLO4zcD8+tyzFO5lKjYmOcfnQROnOEH1r4GEpynEUgPlRzKENiua7Nxt9hu4SegdBqB4t73EYAhbuz8Ykwk8I/1wef4CUTGpqDQ4SIA5WffR2b30dWkDYZBAP9bD5P+neOsH5hPAFtiDgEodSnn4ywJFDLbNp8AKtMMAjdPr8zPP2NSzsflw2+BFH35MZpUv0UItHgH90y+6JvW1yHVBduGVMBbPjd8PzCP32Vz/QRUJyXQq/FOTgBA8Wl/G01InLwdUGW0/fC8+XlIZPPz/ASiRroG9BbvdBEAsAZsKlCO82kBMVeF9BKYOg9YLfARsIC3ee9nwU1AabrkToRuQdmAeQTKwEkgUPXMuJXcbsAKrlLyi5K2/ZT3VnA6rfM6ZoHDzyuHShYmVIuQmyzK6m8BH1ru0LtEqiOHglUQLm7cSrImCidlSXQprUsLPUgpGl2H8hlQmm48lT1U7cs4ubp7yMBouRfyPwYH8dCci6kSAAAAAElFTkSuQmCC"),
        // Please specify the base64 content of a 80x80 pixels image
        ExportMetadata("BigImageBase64", "iVBORw0KGgoAAAANSUhEUgAAAFAAAABQCAYAAACOEfKtAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAZ7SURBVHhe7V09jNxEFHaZMmXKVCFlypQpI9GkvI5Ut06kiNCgk5DIFUiBBgoQ2yAdNATRLAXSQbVKwxUUS5UVDVck0jVIq6C1nbvLndE3XvvGb8bz5/Gux5dP+nSSf795O2/emze2L4reYWCIk9vRKLuj5Dus8HB5K4qXO1Gc7kdxOo/iNDdnchjF6TQaJbvM6JcG28u7UZyOVwaQGMaRo/QoitO96EFyL/ogv0JvGzbidCsaJc+iOF0IDe+ESRbF6SQaLe+Hbcyit83EBq6TrKdvUWn9Bhvb0qnYmI1y1v8ANMqur1yViu8T99kP3DuwaMrGHiq4n3yQfkWbsBlgkO5/r2viNPpwcZU2aX14uLy2+SDRlslhtP3fTdq07sFmDCz3kogKjguWMawNSAtCGu+MmTymTfUPZjx64yFxuUOb7A9w20H2PEJMB72D5XiDGfM0TDK/uSJSleCjrSXRWdBpvAATc3qDy8FZ+2JEUa+jF654/ZMsv/Plm2AJ/bRNhBNqEnMgwVQEjb0/3uZDwME/Z/mVR2L7KjoHFYXr3tzNqI6gcffrY6GNHGfUNHoUJSl6oYro/kPC/R+UBsyj7SSmJlJDE3WpASd/vc13fz0NhnT40RoQUdk4oMDn6QU0BqQCsF82rthu74o6/XKaTPUMc74mATDC/OicbVuk5/m1j4soZ7u9azbpVxK9EBUoJbAQQ0+UsEkA/vLYmZw4be+aTfq1xDKqEsUarXgiYZMA9KDs5GL77S/eOG3vmk36DTinJrsAc9/mvI+nSgBSHAzUNDWw3d4lVfq1bJziGQSPklTA57+fsm2h8PHPXLe3NWBjMMHKvnCwnBAxJNgZMJ1S0xWweHLgkhswFxejsOhMD1Lw0hsQ2Qox4FPhIAWpAX8JbCby/YHlTIQSS7k1GKYvJakBrQVsmB70k3TGslzvQcBG6UV/NTfGgEh3auhFgAXLyT9qd1c/aj/d86K/Wjdhq22SAxT0IsCQSLB54N70GFt60r96bM4yAoOeBBiRlp5ufdYTA1aR2LCAwLONALhgaZTp32fCfp6o1qBKU+Lw3/Pa/qe/nVbXMVjfqNhGf8WqsLBGA6KRs5dntXNVLkndFwYr9+GH4AFDmxYjXPXXWBkQ5Wq6U0MXAXC9o9cXvQlAJUZVA6TuSw1Efwxcb+s7vRYX/QLX2QPvjY9rZStA12N07guiR5cFWR66uqKtfinXZUBa+QDQaN2YpXJfnnBljIEU6L1NywQ2+ht54cLsaXrxAAVNBYyfF4M8DzTWJJfTuS9PGIoeDzTdy1S/ktVKXUdpzAuJa6l6BU8T95URrkvxOhPPNdGvZZXGFI/qigcoqBNw40l9P/Dtc7kLymjqvjI++ukkPyO/HYYR/hidfjPyr5hZ1AJBEwE0aJhGSJC6o8p9ecoiPXDj0/r5Jvq1rNUER+mBcICCJgLee5LlrxZiY3QR0tV9ZZE+Oc7z978RtZnoVxLFlxrYC4CSAxtoKsAlQrq4r22kN9Wv4H7dgBYLSqCNANsISY/Vua9LpLfRLyddWLJY0gRdBMgiJMpT/DG27vvsT/GHUfXuki76a5QubVpUpV0FIIjQcQrXKvfbuC+mgBS68bWkq/4VGxbXLWYkbQTAJcteBmPyrmbrvuU0zibCg230Nz/eYZEPthKwCi5oMF9IsHXf8hxEX1VBQsZ2+lWfGDBMZ9oJkJO6pMp929JZv5C+UGgeKi/pLEDDsjyFnohnZuh+X2yhf0xNVgfc2GCFroUAJeHauHZT/uaLbvpNX8BBjiOc7ENAf+ik3/glbfYStboXUgEYr7AtFNKZi96ArPdpnk7loXkrEyKGBK0BjXsfD8Wz0sjPhgRlDmn1hD4PTaVathYRImgyL5LOe22g+KAEbhr/eCI8+RQSMRZqkvC5W+8rUbz2YPlhsMFwIS8a2AIXsaxYh88k8/ulI7bwZF7uCp7CE6g+4PAEQ5DE07qdAfkQveGw2OIFa1NYrp8ExEm7iGsDg/lyUHSaabRFkWgHHp0RbbsIGKZgb7Z7/h7q+og8z2Oq4gqs0BtWsnvEuZ8k2SeQ5mjKYD3gglXd1xYsbFF8kHG3f2NjkrFAIbzj1ldAKMsZezF72bMrhvYJxTx6vAHXhgfAcAZrGKEAjSleauyoupMcsl7fi8jaNVjPZMn4fks3n7KgsJHvoPYJbDkVFZ/lDgtCSrL/6tCLFOR/p/5jKC4UnTYAAAAASUVORK5CYII="),
        ExportMetadata("BackgroundColor", "#0068F6"),
        ExportMetadata("PrimaryFontColor", "White"),
        ExportMetadata("SecondaryFontColor", "White"),
        ExportMetadata("CliCommandName", "web-resources-as-code"),
        ExportMetadata("CliWorkflowType", "WebResourcesAsCode.AppCode.WebResourcesAsCodeCliWorkflow")]
    public class MyPlugin : PluginBase
    {
        public override IXrmToolBoxPluginControl GetControl()
        {
            return new MyPluginControl();
        }
    }
}