// FIXTURE: intentionally violates docs/STYLE.md. Do not paste into Rhino.
// Non-ascii byte in next line (e-acute):
// café
using System;
public record Foo(int X);
public class Bad {
  void M(object o) {
    if (o is Foo f) { var x = f.X; }
    var label = o switch { Foo g => "f", _ => "o" };
    if (int.TryParse("1", out var n)) { }
    var s = $"value={n}";
    var raw = """multi""";
  }
}
