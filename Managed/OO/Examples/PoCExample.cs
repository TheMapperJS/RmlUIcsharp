using System;

namespace RmlUiSharp.Examples
{
    /// <summary>
    /// Walks through the four PoC test scenarios from poc_specification.md §3.
    /// Requires the native RmlUiWrapper library (and a render/system callback setup,
    /// omitted here for brevity) to actually run.
    /// </summary>
    public static class PoCExample
    {
        public static void Run()
        {
            // 1. Creation & Lifecycle
            using var context = RmlContext.Create("main", 1024, 768);
            using var document = context.LoadDocumentFromMemory(
                "<div id=\"root\"><span>Hello</span></div>", "poc://inline");

            var root = document.RootElement;
            Console.WriteLine($"Root tag: {root?.TagName}");

            // 2. Property Manipulation
            var div = document.GetElementById("root");
            if (div != null)
            {
                div.Id = "renamed-root";
                div.SetClass("active", true);
                Console.WriteLine($"class active? {div.IsClassSet("active")}");
                Console.WriteLine($"attribute id={div.GetAttribute("id")}");
            }

            // 3. DOM Tree Traversal
            if (div != null)
            {
                var children = div.Children;
                if (children.Count > 0)
                    Console.WriteLine($"First child tag: {children[0].TagName}");
            }

            // 4. The "Click" Test
            var button = document.CreateElement("button");
            if (button != null && div != null)
            {
                div.AppendChild(button);
                button.OnClick += e => Console.WriteLine($"Clicked! target={e.TargetId}");
                button.Click(); // simulates the native click path
            }

            // Disposing the document invalidates every RmlElement obtained from it.
            document.Dispose();
            Console.WriteLine($"div still valid? {div?.IsValid}"); // expected: False
        }
    }
}
