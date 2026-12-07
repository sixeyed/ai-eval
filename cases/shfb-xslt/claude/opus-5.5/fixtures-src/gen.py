import json, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from refl import *

ROOT = sys.argv[1]  # .../opus-5.5/fixtures


def write(name, filename, xml, params):
    d = os.path.join(ROOT, name)
    os.makedirs(d, exist_ok=True)
    with open(os.path.join(d, filename), "w", encoding="utf-8") as f:
        f.write(xml_dom_pretty(xml))
    with open(os.path.join(d, "params.json"), "w", encoding="utf-8") as f:
        json.dump(params, f, indent=2)
        f.write("\n")


I32, STR, OBJ = "T:System.Int32", "T:System.String", "T:System.Object"
C, X, P = "Fx.Core", "Fx.Extra", "Fx.Plain"

# ---------------------------------------------------------------------------------------------------------
# basic: the everyday shapes. Members, overloads, inherited members, operators, attached members,
# extension methods, list topics, enum, interface, struct, delegate, assemblies/library data.
# ---------------------------------------------------------------------------------------------------------
def basic():
    W = "T:Fx.Widget"
    asms = [
        assembly(C, "1.0.0.0", file_version="1.0.5.0"),
        assembly(X, "2.0.0.0", file_version="2.0.1.0", info_version="2.0-beta", aptca=True),
        assembly(P, "3.0.0.0"),
    ]
    ext_scale1 = inline_ext("M:Fx.Ext.Scale(Fx.Widget)", "Scale", [param("w", W)])
    ext_scale2 = inline_ext("M:Fx.Ext.Scale(Fx.Widget,System.Int32)", "Scale", [param("w", W), param("n", I32)])
    ext_fit = inline_ext("M:Fx.Ext.Fit(Fx.Widget)", "Fit", [param("w", W)])
    apis = [
        namespace("N:Fx", "Fx", ["T:Fx.Widget", "T:Fx.Base", "T:Fx.Color", "T:Fx.IShape", "T:Fx.Point",
                                 "T:Fx.Handler", "T:Fx.Derived", "T:Fx.Ext"]),
        namespace("N:Fx.Empty", "Fx.Empty", []),
        type_api("T:Fx.Base", "Base", "class", C, "N:Fx",
                 ["M:Fx.Base.#ctor", "M:Fx.Base.Run", "M:Fx.Base.Run(System.Int32)", "M:Fx.Base.Only(System.String)",
                  "M:System.Object.ToString"],
                 descendents=["T:Fx.Derived", "T:Fx.Widget"]),
        type_api(W, "Widget", "class", C, "N:Fx",
                 ["M:Fx.Widget.#ctor", "M:Fx.Widget.#ctor(System.Int32)",
                  "P:Fx.Widget.Size", "P:Fx.Widget.Item(System.Int32)", "P:Fx.Widget.Item(System.String)",
                  "M:Fx.Widget.Draw", "M:Fx.Widget.Draw(Fx.Point)", "M:Fx.Widget.Draw(Fx.Color)",
                  "M:Fx.Widget.Draw(System.String,System.Int32)",
                  "M:Fx.Widget.Single", "M:Fx.Widget.Generic``1(``0)",
                  "E:Fx.Widget.Changed", "F:Fx.Widget.count", "F:Fx.Widget.limit",
                  "M:Fx.Widget.op_Addition(Fx.Widget,Fx.Widget)", "M:Fx.Widget.op_Addition(Fx.Widget,System.Int32)",
                  "M:Fx.Widget.op_Equality(Fx.Widget,Fx.Widget)",
                  "P:Fx.Widget.Attached", "E:Fx.Widget.AttachedEv",
                  "M:Fx.Widget.Grow(Fx.Widget)", "M:Fx.Widget.Grow(Fx.Widget,System.Int32)",
                  "M:Fx.Base.Run", "M:Fx.Base.Run(System.Int32)", "M:Fx.Base.Only(System.String)",
                  "M:System.Object.ToString",
                  ext_scale1, ext_scale2, ext_fit, ext_fit],
                 ancestors=["T:Fx.Base", OBJ]),
        type_api("T:Fx.Color", "Color", "enumeration", C, "N:Fx", ["F:Fx.Color.Red", "F:Fx.Color.Green"],
                 ancestors=["T:System.Enum", OBJ]),
        type_api("T:Fx.IShape", "IShape", "interface", X, "N:Fx", ["M:Fx.IShape.Area", "P:Fx.IShape.Name"], ancestors=[]),
        type_api("T:Fx.Point", "Point", "structure", P, "N:Fx",
                 ["F:Fx.Point.X", "M:Fx.Point.#ctor(System.Int32,System.Int32)", "M:Fx.Point.Equals(System.Object)"],
                 ancestors=["T:System.ValueType", OBJ]),
        type_api("T:Fx.Handler", "Handler", "delegate", C, "N:Fx", [], ancestors=["T:System.MulticastDelegate", OBJ]),
        type_api("T:Fx.Derived", "Derived", "class", P, "N:Fx",
                 ["M:Fx.Base.Run", "M:Fx.Base.Run(System.Int32)", "M:Fx.Derived.Run(System.String)", "M:Fx.Base.Only(System.String)"],
                 ancestors=["T:Fx.Base", OBJ]),
        type_api("T:Fx.Ext", "Ext", "class", C, "N:Fx",
                 ["M:Fx.Ext.Scale(Fx.Widget)", "M:Fx.Ext.Scale(Fx.Widget,System.Int32)", "M:Fx.Ext.Fit(Fx.Widget)"]),
        # Base members
        member("M:Fx.Base.#ctor", ".ctor", "constructor", C, "N:Fx", "T:Fx.Base"),
        member("M:Fx.Base.Run", "Run", "method", C, "N:Fx", "T:Fx.Base", virtual="true"),
        member("M:Fx.Base.Run(System.Int32)", "Run", "method", C, "N:Fx", "T:Fx.Base", params=[param("n", I32)]),
        member("M:Fx.Base.Only(System.String)", "Only", "method", C, "N:Fx", "T:Fx.Base", params=[param("s", STR)],
               returns=tref(STR)),
        # Widget members
        member("M:Fx.Widget.#ctor", ".ctor", "constructor", C, "N:Fx", W),
        member("M:Fx.Widget.#ctor(System.Int32)", ".ctor", "constructor", C, "N:Fx", W, params=[param("n", I32)]),
        member("P:Fx.Widget.Size", "Size", "property", C, "N:Fx", W, returns=tref(I32)),
        member("P:Fx.Widget.Item(System.Int32)", "Item", "property", C, "N:Fx", W, params=[param("i", I32)], returns=tref(STR)),
        member("P:Fx.Widget.Item(System.String)", "Item", "property", C, "N:Fx", W, params=[param("k", STR)], returns=tref(STR)),
        member("M:Fx.Widget.Draw", "Draw", "method", C, "N:Fx", W),
        member("M:Fx.Widget.Draw(Fx.Point)", "Draw", "method", C, "N:Fx", W, params=[param("p", "T:Fx.Point")]),
        member("M:Fx.Widget.Draw(Fx.Color)", "Draw", "method", C, "N:Fx", W, params=[param("c", "T:Fx.Color")]),
        member("M:Fx.Widget.Draw(System.String,System.Int32)", "Draw", "method", C, "N:Fx", W,
               params=[param("s", STR), param("n", I32)]),
        member("M:Fx.Widget.Single", "Single", "method", C, "N:Fx", W, returns=tref(I32)),
        member("M:Fx.Widget.Generic``1(``0)", "Generic", "method", C, "N:Fx", W,
               templates=el("templates", {}, el("template", {"name": "T"})),
               params=[param("t", inner=el("template", {"name": "T", "index": "0", "api": "M:Fx.Widget.Generic``1(``0)"}))]),
        member("E:Fx.Widget.Changed", "Changed", "event", C, "N:Fx", W),
        member("F:Fx.Widget.count", "count", "field", C, "N:Fx", W, visibility="family", returns=tref(I32)),
        member("F:Fx.Widget.limit", "limit", "field", C, "N:Fx", W, returns=tref(I32)),
        member("M:Fx.Widget.op_Addition(Fx.Widget,Fx.Widget)", "Addition", "method", C, "N:Fx", W, subsub="operator",
               params=[param("a", W), param("b", W)], returns=tref(W)),
        member("M:Fx.Widget.op_Addition(Fx.Widget,System.Int32)", "Addition", "method", C, "N:Fx", W, subsub="operator",
               params=[param("a", W), param("b", I32)], returns=tref(W)),
        member("M:Fx.Widget.op_Equality(Fx.Widget,Fx.Widget)", "Equality", "method", C, "N:Fx", W, subsub="operator",
               params=[param("a", W), param("b", W)], returns=tref("T:System.Boolean")),
        # Declared extension-method overloads: no overload topic (OT-5), elements marked overload="true" (MLE-6)
        member("M:Fx.Widget.Grow(Fx.Widget)", "Grow", "method", C, "N:Fx", W, subsub="extension", params=[param("w", W)]),
        member("M:Fx.Widget.Grow(Fx.Widget,System.Int32)", "Grow", "method", C, "N:Fx", W, subsub="extension",
               params=[param("w", W), param("n", I32)]),
        member("P:Fx.Widget.Attached", "Attached", "property", C, "N:Fx", W, subsub="attachedProperty", proc=False),
        member("E:Fx.Widget.AttachedEv", "AttachedEv", "event", C, "N:Fx", W, subsub="attachedEvent", proc=False),
        # Enum fields, interface, struct members
        member("F:Fx.Color.Red", "Red", "field", C, "N:Fx", "T:Fx.Color"),
        member("F:Fx.Color.Green", "Green", "field", C, "N:Fx", "T:Fx.Color"),
        member("M:Fx.IShape.Area", "Area", "method", X, "N:Fx", "T:Fx.IShape", virtual="true", returns=tref("T:System.Double")),
        member("P:Fx.IShape.Name", "Name", "property", X, "N:Fx", "T:Fx.IShape", returns=tref(STR)),
        member("F:Fx.Point.X", "X", "field", P, "N:Fx", "T:Fx.Point", returns=tref(I32)),
        member("M:Fx.Point.#ctor(System.Int32,System.Int32)", ".ctor", "constructor", P, "N:Fx", "T:Fx.Point",
               params=[param("x", I32), param("y", I32)]),
        member("M:Fx.Point.Equals(System.Object)", "Equals", "method", P, "N:Fx", "T:Fx.Point", params=[param("o", OBJ)],
               returns=tref("T:System.Boolean"), virtual="true"),
        member("M:Fx.Derived.Run(System.String)", "Run", "method", P, "N:Fx", "T:Fx.Derived", params=[param("s", STR)]),
        member("M:Fx.Ext.Scale(Fx.Widget)", "Scale", "method", C, "N:Fx", "T:Fx.Ext", params=[param("w", W)]),
        member("M:Fx.Ext.Scale(Fx.Widget,System.Int32)", "Scale", "method", C, "N:Fx", "T:Fx.Ext",
               params=[param("w", W), param("n", I32)]),
        member("M:Fx.Ext.Fit(Fx.Widget)", "Fit", "method", C, "N:Fx", "T:Fx.Ext", params=[param("w", W)]),
    ]
    cases = [
        {"name": "default", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "false", "project": ""},
                                     "AddFilenames": {"namingMethod": "Guid"}}},
        {"name": "allmembers", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "true", "project": "MyProj",
                                                            "derivedTypesLimit": "1"},
                                        "AddFilenames": {"namingMethod": "MemberName"},
                                        "CreateVSToc": {"projectName": "MyProj"}}},
        {"name": "capitalfalse", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "False", "project": "   ",
                                                              "derivedTypesLimit": "abc"},
                                          "AddFilenames": {"namingMethod": "HashedMemberName"},
                                          "CreateVSToc": {"projectName": "", "maxProjectNameLength": "10"}}},
        {"name": "noargs", "args": {}},
        {"name": "derived2", "args": {"ApplyVSDocModel": {"derivedTypesLimit": "2", "project": "P"},
                                      "AddFilenames": {"namingMethod": "guid"},
                                      "CreateVSToc": {"projectName": "Proj", "maxProjectNameLength": "abc"}}},
    ]
    rules = ["AVD-1", "AVD-2", "AVD-3", "AVD-4", "AVD-5", "UAN-1", "UAN-2", "UAN-4", "UAN-5", "UAN-6", "UAN-8",
             "ALD-1", "ALD-2", "ALD-3", "ALD-4", "ALD-5", "ALD-6",
             "TT-1", "TT-2", "TT-3", "TT-4", "TT-5", "TT-6", "TT-7", "TT-8", "TT-9", "TT-10", "TT-11", "TT-12", "TT-13",
             "AML-1", "AML-2", "AML-3", "AML-4", "AML-5",
             "MLE-1", "MLE-3", "MLE-4", "MLE-5", "MLE-6", "MLE-7",
             "OT-1", "OT-2", "OT-3", "OT-4", "OT-5", "OT-6",
             "GSS-1", "GSS-2", "GSS-3", "GSS-4", "GSS-5", "GSS-6", "GSS-14", "GSS-15", "GSS-16",
             "RTM-1", "RTM-2", "RTM-3", "AF-1", "AF-2", "AF-4", "AF-5", "AF-6", "AF-7", "AF-8", "AF-9", "AF-10", "AF-13",
             "TOC-1", "TOC-2", "TOC-6", "TOC-12", "TOC-13", "TOC-14", "TOC-15", "TOC-16", "TOC-17", "TOC-18",
             "TOC-19", "TOC-20", "TOC-21", "TOC-22", "TOC-26", "ENG-1", "ENG-2", "ENG-5", "ENG-6"]
    write("basic", "reflection.org", reflection(asms, apis),
          {"description": "Everyday shapes: overloads, inheritance, operators, attached members, extension methods, "
                          "list topics, enum/interface/struct/delegate, assembly version data.",
           "start": "ApplyVSDocModel", "rules": rules, "cases": cases})



# ---------------------------------------------------------------------------------------------------------
# eii: explicit interface implementations
# ---------------------------------------------------------------------------------------------------------
def eii():
    A = "Ei.Lib"
    I, IM, IMPL, SUB = "T:Ei.IFoo", "T:Ei.IMissing", "T:Ei.Impl", "T:Ei.Sub"
    def e(mid, name, iface, imember, params=(), vis="private", virtual="true", **kw):
        return member(mid, name, kw.pop("subgroup", "method"), A, "N:Ei", kw.pop("type_id", IMPL), params=params,
                      eii=(iface, imember), visibility=vis, virtual=virtual, **kw)
    impl_elems = ["M:Ei.Impl.Ei#IFoo#Do", "M:Ei.Impl.Ei#IFoo#Do(System.Int32)", "P:Ei.Impl.Ei#IFoo#Name",
                  "M:Ei.Impl.Ei#IMissing#Go", "M:Ei.Impl.Do", "M:Ei.Impl.Do(System.String)",
                  "M:Ei.Impl.Ei#IFoo#Map``1(``0)", "M:Ei.Impl.Ei#IFoo#Map``1(``0,System.Int32)",
                  el("element", {"api": "M:Ei.Impl.Ei#IFoo#Legacy", "netfw": "2.0"}),
                  el("element", {"api": "M:Ei.Base.Ei#IFoo#Legacy", "netfw": "1.0"}),
                  "M:Ei.Impl.Ei#IFoo#Legacy(System.Int32)",
                  "M:Ei.Impl.Ei#IOther#Do"]
    tmpl = el("templates", {}, el("template", {"name": "T"}))
    apis = [
        namespace("N:Ei", "Ei", [I, IMPL, SUB, "T:Ei.IOther", "T:Ei.Base"]),
        type_api("T:Ei.Base", "Base", "class", A, "N:Ei", ["M:Ei.Base.Ei#IFoo#Legacy"], descendents=[IMPL]),
        e("M:Ei.Base.Ei#IFoo#Legacy", "Ei.IFoo.Legacy", I, "M:Ei.IFoo.Legacy", type_id="T:Ei.Base",
          versions=el("versions", {}, el("versions", {"name": "netfw"}))),
        type_api(I, "IFoo", "interface", A, "N:Ei", ["M:Ei.IFoo.Do", "M:Ei.IFoo.Do(System.Int32)", "P:Ei.IFoo.Name",
                                                      "M:Ei.IFoo.Map``1(``0)", "M:Ei.IFoo.Legacy"], ancestors=[]),
        type_api("T:Ei.IOther", "IOther", "interface", A, "N:Ei", ["M:Ei.IOther.Do"], ancestors=[]),
        type_api(IMPL, "Impl", "class", A, "N:Ei", impl_elems, descendents=[SUB]),
        type_api(SUB, "Sub", "class", A, "N:Ei", ["M:Ei.Impl.Ei#IFoo#Do", "M:Ei.Impl.Ei#IFoo#Do(System.Int32)",
                                                   "M:Ei.Sub.Extra"], ancestors=[IMPL, OBJ]),
        member("M:Ei.IFoo.Do", "Do", "method", A, "N:Ei", I, virtual="true"),
        member("M:Ei.IFoo.Do(System.Int32)", "Do", "method", A, "N:Ei", I, virtual="true", params=[param("n", I32)]),
        member("P:Ei.IFoo.Name", "Name", "property", A, "N:Ei", I, virtual="true", returns=tref(STR)),
        member("M:Ei.IFoo.Map``1(``0)", "Map", "method", A, "N:Ei", I, virtual="true", templates=tmpl),
        member("M:Ei.IFoo.Legacy", "Legacy", "method", A, "N:Ei", I, virtual="true"),
        member("M:Ei.IOther.Do", "Do", "method", A, "N:Ei", "T:Ei.IOther", virtual="true"),
        e("M:Ei.Impl.Ei#IFoo#Do", "Do", I, "M:Ei.IFoo.Do"),
        e("M:Ei.Impl.Ei#IFoo#Do(System.Int32)", "Do", I, "M:Ei.IFoo.Do(System.Int32)", params=[param("n", I32)]),
        e("P:Ei.Impl.Ei#IFoo#Name", "Name", I, "P:Ei.IFoo.Name", subgroup="property", returns=tref(STR)),
        e("M:Ei.Impl.Ei#IMissing#Go", "Go", IM, "M:Ei.IMissing.Go"),
        member("M:Ei.Impl.Do", "Do", "method", A, "N:Ei", IMPL),
        member("M:Ei.Impl.Do(System.String)", "Do", "method", A, "N:Ei", IMPL, params=[param("s", STR)]),
        e("M:Ei.Impl.Ei#IFoo#Map``1(``0)", "Map", I, "M:Ei.IFoo.Map``1(``0)", templates=tmpl,
          params=[param("t", inner=el("template", {"name": "T", "index": "0"}))]),
        e("M:Ei.Impl.Ei#IFoo#Map``1(``0,System.Int32)", "Map", I, "M:Ei.IFoo.Map``1(``0)", templates=tmpl,
          params=[param("t", inner=el("template", {"name": "T", "index": "0"})), param("n", I32)]),
        # Dotted EII names: GetSignature swaps '.' for '#' only for private + virtual members
        e("M:Ei.Impl.Ei#IFoo#Legacy", "Ei.IFoo.Legacy", I, "M:Ei.IFoo.Legacy",
          versions=el("versions", {}, el("versions", {"name": "netfw"}))),
        e("M:Ei.Impl.Ei#IFoo#Legacy(System.Int32)", "Ei.IFoo.Legacy", I, "M:Ei.IFoo.Legacy", params=[param("n", I32)]),
        # Same name as IFoo.Do but a different interface: a separate EII overload set
        e("M:Ei.Impl.Ei#IOther#Do", "Do", "T:Ei.IOther", "M:Ei.IOther.Do"),
        member("M:Ei.Sub.Extra", "Extra", "method", A, "N:Ei", SUB),
    ]
    write("eii", "reflection.org", reflection([assembly(A, "1.2.3.4")], apis),
          {"description": "Explicit interface implementations: overloaded, single, missing interface, generic ticks, "
                           "dotted private-virtual names, inherited EII overloads, same name on two interfaces.",
           "start": "ApplyVSDocModel",
           "rules": ["UAN-3", "UAN-7", "MLE-2", "OT-6", "GSS-15", "GSS-17", "ENG-6"],
           "cases": [{"name": "default", "args": {"ApplyVSDocModel": {"project": "EiProj"}}},
                     {"name": "allmembers", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "true"},
                                                     "AddFilenames": {"namingMethod": "MemberName"}}}]})


# ---------------------------------------------------------------------------------------------------------
# versions: VersionBuilder-merged data. Signature sets, version groups, latest-version selection.
# ---------------------------------------------------------------------------------------------------------
def versions():
    A = "V.Lib"
    SVC, BASE = "T:V.Svc", "T:V.Base"
    def vers(*groups):
        return el("versions", {}, *[el("versions", {"name": g}, el("version", {"name": g + "-v"})) for g in groups])
    def ve(api, **versions_):
        return el("element", {"api": api, **versions_})
    svc_elems = [
        # a) inherited in one version, overridden in another: same signature, different ids
        ve("M:V.Base.Send(System.Int32)", netfw="9.0", netcf="3.5", netmf="1.0", netcore="5.0"),
        ve("M:V.Svc.Send(System.Int32)", netfw="10.0", netmf="2.0"),
        ve("M:V.Svc.Send(System.String)", netfw="10.0"),
        # b) same signature, same version value: removeElementsOfSameVersion collapses, both emit
        ve("M:V.Base.Recv(System.Int32)", netfw="4.0"),
        ve("M:V.Svc.Recv(System.Int32)", netfw="4.0"),
        ve("M:V.Svc.Recv", netfw="4.0"),
        # c) tie for latest in the primary group
        ve("M:V.Base.Tie(System.Int32)", netcf="3.5", netfw="4.0"),
        ve("M:V.Svc.Tie(System.Int32)", netfw="4.0"),
        ve("M:V.Svc.Tie", netfw="4.0"),
        # e) same params, different return type: separate signatures
        ve("M:V.Base.Get(System.Int32)", netfw="2.0"),
        ve("M:V.Svc.Get(System.Int32)", netfw="4.0"),
        ve("M:V.Svc.Get", netfw="4.0"),
        # f) same signature, members without <versions>: primary falls back to the first survivor
        ve("M:V.Base.Plain(System.Int32)", a="1"),
        ve("M:V.Svc.Plain(System.Int32)", a="2"),
        ve("M:V.Svc.Plain", a="3"),
        # g) same signature, no 2nd attribute at all
        ve("M:V.Base.Bare(System.Int32)"),
        ve("M:V.Svc.Bare(System.Int32)"),
        ve("M:V.Svc.Bare"),
        # i) culture vs ordinal version comparison
        ve("M:V.Base.Cmp(System.Int32)", netfw="1.0a"),
        ve("M:V.Svc.Cmp(System.Int32)", netfw="1.0B"),
        ve("M:V.Svc.Cmp", netfw="1.0"),
        # j) api node first in document order, then an inline element with the same signature, other version
        ve("M:V.Base.Ping(V.Svc)", netfw="1.0"),
        # h) inline extension elements with versions (dropped by removeElementsOfSameVersion)
        el("element", {"api": "M:V.Ext.Ping(V.Svc)", "netfw": "4.0", "source": "extension"},
           el("apidata", {"name": "Ping", "group": "member", "subgroup": "method", "subsubgroup": "extension"}),
           el("parameters", {}, param("s", SVC))),
        el("element", {"api": "M:V.Ext2.Ping(V.Svc)", "netfw": "3.0", "source": "extension"},
           el("apidata", {"name": "Ping", "group": "member", "subgroup": "method", "subsubgroup": "extension"}),
           el("parameters", {}, param("s", SVC))),
    ]
    def m(mid, name, tid, params=(), returns=None, v=("netfw",)):
        return member(mid, name, "method", A, "N:V", tid, params=params, returns=returns,
                      versions=vers(*v) if v else None)
    apis = [
        namespace("N:V", "V", [BASE, SVC]),
        type_api(BASE, "Base", "class", A, "N:V", [
            "M:V.Base.Send(System.Int32)", "M:V.Base.Recv(System.Int32)", "M:V.Base.Tie(System.Int32)",
            "M:V.Base.Get(System.Int32)", "M:V.Base.Plain(System.Int32)", "M:V.Base.Bare(System.Int32)",
            "M:V.Base.Cmp(System.Int32)", "M:V.Base.Ping(V.Svc)"]),
        m("M:V.Base.Cmp(System.Int32)", "Cmp", BASE, [param("n", I32)]),
        member("M:V.Base.Ping(V.Svc)", "Ping", "method", A, "N:V", BASE, subsub="extension", params=[param("s", SVC)],
               versions=vers("netfw")),
        m("M:V.Base.Send(System.Int32)", "Send", BASE, [param("n", I32)], v=("netfw", "netcf", "netmf", "netcore")),
        m("M:V.Base.Recv(System.Int32)", "Recv", BASE, [param("n", I32)]),
        m("M:V.Base.Tie(System.Int32)", "Tie", BASE, [param("n", I32)]),
        m("M:V.Base.Get(System.Int32)", "Get", BASE, [param("n", I32)], returns=tref(STR)),
        m("M:V.Base.Plain(System.Int32)", "Plain", BASE, [param("n", I32)], v=()),
        m("M:V.Base.Bare(System.Int32)", "Bare", BASE, [param("n", I32)]),
        type_api(SVC, "Svc", "class", A, "N:V", svc_elems, ancestors=[BASE, OBJ]),
        m("M:V.Svc.Send(System.Int32)", "Send", SVC, [param("n", I32)], v=("netfw", "netcf", "netmf", "netcore")),
        m("M:V.Svc.Send(System.String)", "Send", SVC, [param("s", STR)]),
        m("M:V.Svc.Recv(System.Int32)", "Recv", SVC, [param("n", I32)]),
        m("M:V.Svc.Recv", "Recv", SVC),
        m("M:V.Svc.Tie(System.Int32)", "Tie", SVC, [param("n", I32)]),
        m("M:V.Svc.Tie", "Tie", SVC),
        m("M:V.Svc.Get(System.Int32)", "Get", SVC, [param("n", I32)], returns=tref(I32)),
        m("M:V.Svc.Get", "Get", SVC),
        m("M:V.Svc.Plain(System.Int32)", "Plain", SVC, [param("n", I32)], v=()),
        m("M:V.Svc.Plain", "Plain", SVC, v=()),
        m("M:V.Svc.Bare(System.Int32)", "Bare", SVC, [param("n", I32)]),
        m("M:V.Svc.Bare", "Bare", SVC),
        m("M:V.Svc.Cmp(System.Int32)", "Cmp", SVC, [param("n", I32)]),
        m("M:V.Svc.Cmp", "Cmp", SVC),
    ]
    write("versions", "reflection.org", reflection([assembly(A, "4.0.0.0")], apis),
          {"description": "VersionBuilder-merged reflection: signature sets across versions, latest-version selection "
                          "(string compare), ties, 4 version groups, collapsing same-version sets, missing <versions>.",
           "start": "ApplyVSDocModel",
           "rules": ["GSS-7", "GSS-8", "GSS-9", "GSS-10", "GSS-11", "GSS-12", "GSS-13", "GSS-6", "UAN-8"],
           "cases": [{"name": "default", "args": {}},
                     {"name": "allmembers", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "yes"}}}]})


# ---------------------------------------------------------------------------------------------------------
# quirks: odd but well-formed input that exercises the stylesheets' less obvious branches
# ---------------------------------------------------------------------------------------------------------
def quirks():
    A = "Q.Lib"
    T = "T:Q.T"
    odd_containers = el("containers", {}, tref(T), el("note", {}, text="dropped"), el("namespace", {"api": "N:Q"}),
                        el("library", {"assembly": A, "module": A}, el("assemblydata", {"version": "0"}),
                           el("extra", {})),
                        el("library", {"assembly": "Q.Missing", "module": "Q.Missing"}))
    twin = [assembly(A, "1.0.0.0", file_version="1.0.0.1"), assembly(A, "1.5.0.0"),
            assembly("Q.Aptca", "1.0.0.0", aptca=True)]
    apis = [
        el("api", {"id": "N:Q"}, el("topicdata", {"group": "preexisting"}), el("apidata", {"name": "Q", "group": "namespace"}),
           el("elements", {}, el("element", {"api": T}), el("element", {"api": "T:Q.X"}), el("element", {"api": "T:Q.Dual"}),
              el("element", {"api": "T:Q.Odd"}), el("element", {"api": "T:Q.E"}), el("element", {"api": "T:Q.NoKids"}))),
        el("api", {"id": "G:Q.Unknown"}, el("apidata", {"name": "Unknown", "group": "weird"}),
           el("memberdata", {"visibility": "public"}), text_child()),
        type_api(T, "T", "class", A, "N:Q", [
            "M:Q.T.Nameless", "M:Q.T.Nameless(System.Int32)",
            "M:Q.T.Q#IX#Go(", "M:Q.T.Q#IX#Go(System.Int32)",
            "M:Q.T.Z", "M:Q.T.Z(System.Int32)", "M:Q.T.Odd", "M:Q.T.Aptca"]),
        member("M:Q.T.Nameless", None, "method", A, "N:Q", T),
        member("M:Q.T.Nameless(System.Int32)", None, "method", A, "N:Q", T, params=[param("n", I32)]),
        member("M:Q.T.Q#IX#Go(", "Go", "method", A, "N:Q", T, eii=("T:Q.IX", "M:Q.IX.Go"), visibility="private", virtual="true"),
        member("M:Q.T.Q#IX#Go(System.Int32)", "Go", "method", A, "N:Q", T, eii=("T:Q.IX", "M:Q.IX.Go"),
               visibility="private", virtual="true", params=[param("n", I32)]),
        member("M:Q.T.Z", "Z", "method", A, "N:Q", T),
        # Two proceduredata: the first has no eii, the second says eii="true"
        el("api", {"id": "M:Q.T.Z(System.Int32)"},
           el("apidata", {"name": "Z", "group": "member", "subgroup": "method"}),
           el("memberdata", {"visibility": "public"}),
           el("proceduredata", {"virtual": "false", "eii": "false"}), el("proceduredata", {"eii": "true"}),
           el("parameters", {}, param("n", I32)),
           containers(A, "N:Q", T)),
        el("api", {"id": "M:Q.T.Odd"}, el("apidata", {"name": "Odd", "group": "member", "subgroup": "method"}),
           el("memberdata", {"visibility": "public"}, el("child", {})), odd_containers),
        member("M:Q.T.Aptca", "Aptca", "method", "Q.Aptca", "N:Q", T),
        # The signature ".X" also occurs earlier in the id "M:Q.X.X"
        type_api("T:Q.Y", "Y", "class", A, "N:Q", ["M:Q.Y.X"]),
        member("M:Q.Y.X", "X", "method", A, "N:Q", "T:Q.Y"),
        type_api("T:Q.X", "X", "class", A, "N:Q", [el("element", {"api": "M:Q.X.X", "v": "2"}),
                                                   el("element", {"api": "M:Q.Y.X", "v": "1"}), "M:Q.X.X(System.Int32)"],
                 ancestors=["T:Q.Y"]),
        member("M:Q.X.X", "X", "method", A, "N:Q", "T:Q.X"),
        member("M:Q.X.X(System.Int32)", "X", "method", A, "N:Q", "T:Q.X", params=[param("n", I32)]),
        # Two apidata: matches both the member and the type template; the type template (declared last) wins
        el("api", {"id": "T:Q.Dual"}, el("apidata", {"name": "Dual", "group": "member", "subgroup": "class"}),
           el("apidata", {"name": "Dual", "group": "type", "subgroup": "class"}),
           el("elements", {}, el("element", {"api": "M:Q.Dual.Go"})), containers(A, "N:Q")),
        member("M:Q.Dual.Go", "Go", "method", A, "N:Q", "T:Q.Dual"),
        # Elements with a non-element child only, and a type with an empty elements list
        el("api", {"id": "T:Q.Odd"}, el("apidata", {"name": "Odd", "group": "type", "subgroup": "class"}),
           el("elements", {}, el("note", {})), containers(A, "N:Q")),
        el("api", {"id": "T:Q.NoKids"}, el("apidata", {"name": "NoKids", "group": "type", "subgroup": "class"}),
           el("elements", {}), containers(A, "N:Q")),
        # Enum with descendents: gets the derived-types family link but no derived-types topic
        type_api("T:Q.E", "E", "enumeration", A, "N:Q", ["F:Q.E.One"], ancestors=["T:System.Enum"], descendents=["T:Q.Fake"]),
        member("F:Q.E.One", "One", "field", A, "N:Q", "T:Q.E"),
        # A member with no containing type
        member("M:Q.Orphan", "Orphan", "method", A, "N:Q", None),
    ]
    write("quirks", "reflection.org",
          reflection(twin, apis, root_attrs={"version": "2", "tool": "synthetic"}, extra_root=el("dropme", {}, text="x"),
                     apis_attrs={"count": "99"}),
          {"description": "Odd but well-formed input: existing topicdata, nameless members, ids ending in '(', repeated "
                          "signatures in ids, two proceduredata, two apidata, reordered containers, missing/duplicate "
                          "assemblies, enum with descendents, orphan member, root attributes and extra children.",
           "start": "ApplyVSDocModel",
           "rules": ["AVD-1", "AVD-4", "UAN-4", "UAN-9", "UAN-10", "MLE-4", "MLE-8", "GSS-5", "GSS-17", "GSS-18",
                     "TT-1", "TT-5", "TT-7", "ALD-2", "ALD-6", "ENG-4", "AF-1", "AF-2"],
           "cases": [{"name": "default", "args": {}},
                     {"name": "allmembers", "args": {"ApplyVSDocModel": {"IncludeAllMembersTopic": "true",
                                                                         "derivedTypesLimit": "0", "project": " P "}}}]})


def text_child():
    return el("attributes", {}, el("attribute", {}, tref("T:Q.Attr"), el("argument", {}, el("value", {}, text="text value"))))


# ---------------------------------------------------------------------------------------------------------
# af-names: AddFilenames de-duplication and naming methods (input is reflection.nofilenames)
# ---------------------------------------------------------------------------------------------------------
def af_names():
    ids = ["T:A.B", "T:A.B", "M:A.B.C(System.Int32)", "M:A.B.C(System.String)", "M:A.B.C_1", "M:A.B.C",
           "Overload:A.B.C", "Overload:A.B.C", "M:A.B.Op``1(``0)", "M:A.B.X#Y", "T:A.B`1", "T:A.b",
           "T:A.Ünïcode", "M:A.B.Broken(", "P:A.B.Item(System.Int32)", "P:A.B.Item(System.String)",
           "E:A.B.With Space<T>*?|", "T:" + "Very.Long.Namespace." * 12 + "Type", "N:A", "N:A",
           "R:Project", "Overload:A.B.Item"]
    apis = []
    for i, id_ in enumerate(ids):
        kids = [el("apidata", {"name": "n%d" % i, "group": "member"}), el("topicdata", {"group": "api",
               **({"notopic": "yes"} if id_ == "P:A.B.Item(System.String)" else {})})]
        if i == 0:
            kids.append(text_child())
        apis.append(el("api", {"id": id_, "extra": str(i)}, *kids))
    xml = reflection([assembly("A", "1.0.0.0")], apis, root_attrs={"version": "2"}, extra_root=el("dropme", {}),
                     apis_attrs={"count": "22"})
    # A text node directly inside an <api> (AF-2 copies only element children)
    xml = xml.replace('<api id="T:A.b" extra="11">', '<api id="T:A.b" extra="11">loose text')
    write("af-names", "reflection.nofilenames", xml,
          {"description": "AddFilenames naming methods and de-duplication: repeated ids, suffix collisions, Overload: "
                          "duplicates, invalid filename characters, case-only differences, non-ASCII, long ids.",
           "start": "AddFilenames",
           "rules": ["AF-1", "AF-2", "AF-3", "AF-4", "AF-5", "AF-6", "AF-7", "AF-8", "AF-9", "AF-10", "AF-11", "AF-13",
                     "RTM-2", "RTM-3"],
           "cases": [{"name": "default", "args": {}},
                     {"name": "membername", "args": {"AddFilenames": {"namingMethod": "MemberName"}}},
                     {"name": "hashed", "args": {"AddFilenames": {"namingMethod": "HashedMemberName"}}},
                     {"name": "lowerguid", "args": {"AddFilenames": {"namingMethod": "guid"}}},
                     {"name": "empty", "args": {"AddFilenames": {"namingMethod": ""}}}]})


# ---------------------------------------------------------------------------------------------------------
# empty: no apis at all
# ---------------------------------------------------------------------------------------------------------
def empty():
    write("empty", "reflection.org", reflection([], []),
          {"description": "No assemblies and no apis.", "start": "ApplyVSDocModel", "rules": ["RTM-1", "TOC-8"],
           "cases": [{"name": "default", "args": {}},
                     {"name": "project", "args": {"ApplyVSDocModel": {"project": "Empty"}}}]})


# ---------------------------------------------------------------------------------------------------------
# CreateVSToc fixtures: input is reflection.xml (post ApplyVSDocModel + AddFilenames shape)
# ---------------------------------------------------------------------------------------------------------
def tapi(id_, apigroup=None, name=None, subgroup=None, topic=None, elements=None, asm=None, asm2=None,
         file=True, extra="", apidata2=None):
    td = el("topicdata", topic) if topic is not None else ""
    ad = el("apidata", {"name": name, "group": apigroup, "subgroup": subgroup}) if apigroup or name else ""
    elems = el("elements", {}, *[e if e.startswith("<") else el("element", {"api": e}) for e in elements]) \
        if elements is not None else ""
    libs = ""
    if asm:
        libs = el("containers", {}, el("library", {"assembly": asm}, el("assemblydata", {"version": "1"})),
                  el("library", {"assembly": asm2}) if asm2 else "", el("namespace", {"api": "N:x"}))
    f = el("file", {"name": "f_" + id_.replace(":", "_")}) if file else ""
    return el("api", {"id": id_}, td, ad, apidata2 or "", elems, libs, extra, f)


def toc_write(name, apis, rules, cases, description):
    write(name, "reflection.xml", reflection([assembly("A", "1.0.0.0")], apis),
          {"description": description, "start": "CreateVSToc", "rules": rules, "cases": cases})


def toc_fixtures():
    G = {"group": "api"}
    LONG = "Zeta.Very.Long.Assembly.Name.For.Shortening"

    def lst(kind, tid, elems, asm=LONG):
        return tapi(f"{kind}.{tid}", "type", tid[2:], "class",
                    {"name": tid, "group": "list", "subgroup": kind, "typeTopicId": tid}, elems, asm)

    W = "T:Zeta.Widget"
    names = ["Zeta", "alpha", "Alpha", "_Under", "a.b", "a_b", "Ab", "aB", "Ärger", "a-b", "a b", "co-op", "coop"]
    ns_apis = [tapi(f"N:{n}", "namespace", n, topic=G, elements=[]) for n in names[1:]]
    apis = [
        # Lists appear in a different document order from the one CreateVSToc emits them in (TOC-20)
        lst("AttachedEvents", W, ["E:Zeta.Widget.AE"]),
        lst("Fields", W, ["F:Zeta.Widget.f"]),
        tapi("N:Zeta", "namespace", "Zeta", topic=G, elements=[
            W, "T:Zeta.Color", "T:Zeta.Del", "T:Zeta.S", "T:Zeta.I", "T:Zeta.NoTopic", "T:Missing", "T:Zeta.Dup",
            "T:Zeta.Both", "T:Zeta.A"]),
        *ns_apis,
        tapi(W, "type", "Widget", "class", {"group": "api", "allMembersTopicId": "AllMembers.T:Zeta.Widget"},
             ["M:Zeta.Widget.Run"], LONG),
        tapi("AllMembers.T:Zeta.Widget", "type", "Widget", "class",
             {"name": "Widget", "group": "list", "subgroup": "members", "typeTopicId": W},
             ["Overload:Zeta.Widget.#ctor", "M:Zeta.Widget.Run", "M:Base.Inherited", "M:Zeta.Widget.#cctor"], LONG),
        tapi("Overload:Zeta.Widget.#ctor", "member", ".ctor", "constructor",
             {"name": ".ctor", "group": "list", "subgroup": "overload"},
             ["M:Zeta.Widget.#ctor", "M:Zeta.Widget.#ctor(System.Int32)", "M:Other.Base.#ctor"], "Fx.Other"),
        tapi("M:Zeta.Widget.#ctor", "member", ".ctor", "constructor", G, None, "Fx.Ctor"),
        tapi("M:Zeta.Widget.#ctor(System.Int32)", "member", ".ctor", "constructor", G, None, "Fx.Ctor"),
        tapi("M:Zeta.Widget.#cctor", "member", ".cctor", "constructor", G, None, LONG),
        tapi("M:Other.Base.#ctor", "member", ".ctor", "constructor", G, None, "Fx.Other"),
        lst("Properties", W, ["P:Zeta.Widget.Size"]),
        lst("Methods", W, ["M:Zeta.Widget.zed", "M:Zeta.Widget.Alpha", "M:Zeta.Widget.Zeta#IFoo#Bar", "M:Zeta.Widget.beta",
                           "Overload:Zeta.Widget.Run", "M:Base.Inherited", "M:Zeta.Widget.Missing",
                           "M:Zeta.Widget._x", "M:Zeta.Widget.Ärger", "M:Zeta.Widget.alpha"]),
        lst("Events", W, ["E:Zeta.Widget.Changed"]),
        lst("Operators", W, ["M:Zeta.Widget.op_Addition(Zeta.Widget,Zeta.Widget)"]),
        lst("AttachedProperties", W, ["P:Zeta.Widget.AP"]),
        tapi("Overload:Zeta.Widget.Run", "member", "Run", "method", {"name": "Run", "group": "list", "subgroup": "overload"},
             ["M:Zeta.Widget.Run", "M:Zeta.Widget.Run(System.Int32)", "M:Base.Run"], "Fx.Other"),
        *[tapi(f"M:Zeta.Widget.{n}", "member", n, "method", G, None, LONG)
          for n in ["zed", "Alpha", "beta", "Run", "Run(System.Int32)", "_x", "Ärger", "alpha"]],
        tapi("M:Zeta.Widget.Zeta#IFoo#Bar", "member", "Bar", "method", {"group": "api", "eiiName": "IFoo.Bar"}, None, LONG),
        tapi("M:Base.Inherited", "member", "Inherited", "method", G, None, "Base"),
        tapi("M:Base.Run", "member", "Run", "method", G, None, "Base"),
        tapi("P:Zeta.Widget.Size", "member", "Size", "property", G, None, LONG),
        tapi("E:Zeta.Widget.Changed", "member", "Changed", "event", G, None, LONG),
        tapi("M:Zeta.Widget.op_Addition(Zeta.Widget,Zeta.Widget)", "member", "Addition", "method", G, None, LONG),
        tapi("F:Zeta.Widget.f", "member", "f", "field", G, None, LONG),
        tapi("P:Zeta.Widget.AP", "member", "AP", "property", G, None, LONG),
        tapi("E:Zeta.Widget.AE", "member", "AE", "event", G, None, LONG),
        tapi("T:Zeta.Color", "type", "Color", "enumeration", G, ["F:Zeta.Color.Red"], "Short"),
        tapi("F:Zeta.Color.Red", "member", "Red", "field", {"group": "api", "notopic": ""}, None, "Short"),
        tapi("T:Zeta.Del", "type", "Del", "delegate", G, [], "Short"),
        tapi("T:Zeta.S", "type", "S", "structure", G, ["M:Zeta.S.#ctor(System.Int32)", "M:Other.S.#ctor", "F:Zeta.S.x"],
             "First.Lib", asm2="Second.Lib"),
        tapi("M:Zeta.S.#ctor(System.Int32)", "member", ".ctor", "constructor", G, None, "First.Lib"),
        tapi("M:Other.S.#ctor", "member", ".ctor", "constructor", G, None, "First.Lib"),
        tapi("F:Zeta.S.x", "member", "x", "field", G, None, "First.Lib"),
        lst("Fields", "T:Zeta.S", ["F:Zeta.S.x"], "First.Lib"),
        tapi("T:Zeta.I", "type", "I", "interface", G, ["M:Zeta.I.Go"], "Short"),
        lst("Methods", "T:Zeta.I", ["M:Zeta.I.Go"], "Short"),
        tapi("M:Zeta.I.Go", "member", "Go", "method", G, None, "Short"),
        # No topicdata group="api": no template matches, so the built-in rule emits descendant text (TOC-24)
        tapi("T:Zeta.NoTopic", "type", "NoTopic", "class", None, [], "Short",
             extra=el("attributes", {}, el("attribute", {}, el("argument", {}, el("value", {}, text="builtin text"))))),
        # The same id on two apis: key() returns both, in document order (TOC-26)
        tapi("T:Zeta.Dup", "type", "Dup", "class", G, [], "Dup.One"),
        tapi("T:Zeta.Dup", "type", "Dup", "class", G, [], "Dup.Two"),
        # Matches the namespace and the type template; the type template (declared later) wins (TOC-25)
        tapi("T:Zeta.Both", "namespace", "Both", None, G, [], "Short",
             apidata2=el("apidata", {"name": "Both", "group": "type", "subgroup": "class"})),
        tapi("T:Zeta.A", "type", "A", "class", G, [], "A" * 12),
    ]
    toc_write("toc-namespaces", apis,
              ["TOC-1", "TOC-2", "TOC-6", "TOC-12", "TOC-13", "TOC-14", "TOC-15", "TOC-16", "TOC-17", "TOC-18",
               "TOC-19", "TOC-20", "TOC-21", "TOC-22", "TOC-24", "TOC-25", "TOC-26", "ENG-5"],
              [{"name": "default", "args": {}},
               {"name": "proj", "args": {"CreateVSToc": {"projectName": "Proj"}}},
               {"name": "max10", "args": {"CreateVSToc": {"maxProjectNameLength": "10"}}},
               {"name": "max11", "args": {"CreateVSToc": {"maxProjectNameLength": "11", "projectName": "P"}}},
               {"name": "maxabc", "args": {"CreateVSToc": {"maxProjectNameLength": "abc"}}},
               {"name": "max0", "args": {"CreateVSToc": {"maxProjectNameLength": "0"}}},
               {"name": "max12", "args": {"CreateVSToc": {"maxProjectNameLength": " 12 "}}}],
              "No root: namespaces sorted by name (culture-sensitive), types by id, full member list tree, "
              "component name shortening, built-in template fallback, template conflict, duplicate ids.")

    ns = lambda id_, name, elems: tapi(id_, "namespace", name, topic=G, elements=elems)
    common = [ns("N:b", "b", ["T:b.Z", "T:b.A"]), ns("N:A", "A", []),
              tapi("T:b.A", "type", "A", "class", G, [], "Lib"), tapi("T:b.Z", "type", "Z", "enumeration", G, [], "Lib")]
    toc_write("toc-root-apidata", [
        tapi("R:Other", None, topic={"group": "root"}, elements=["N:A"]),
        tapi("R:Proj", "root", "Proj", topic=G, elements=["N:b", "N:A", "N:Grp", "N:Gone"]),
        tapi("N:Grp", "namespaceGroup", "Grp", topic=G, elements=["N:b"]),
        *common],
        ["TOC-3", "TOC-9", "TOC-11"],
        [{"name": "default", "args": {"CreateVSToc": {"projectName": "Proj"}}}],
        "apidata/@group='root' wins over topicdata root; namespaces sorted by name; namespace group topic.")
    toc_write("toc-root-topicdata", [
        tapi("G:RootGroup", None, topic={"group": "rootGroup"}, elements=["N:A"]),
        tapi("R:Proj", None, topic={"group": "root"}, elements=["N:b", "N:A"]),
        tapi("R:Second", None, topic={"group": "root"}, elements=["N:A"]),
        *common],
        ["TOC-4", "TOC-9"], [{"name": "default", "args": {}}],
        "topicdata/@group='root' (as ApplyVSDocModel's project topic emits it), two roots in document order.")
    toc_write("toc-rootgroup", [
        tapi("G:Root", None, topic={"group": "rootGroup"}, elements=["N:Zed", "N:G1"]),
        tapi("N:G1", "namespaceGroup", "G1", topic=G, elements=["N:b", "N:A"]),
        ns("N:Zed", "Zed", []), *common],
        ["TOC-5", "TOC-10", "TOC-11"], [{"name": "default", "args": {"CreateVSToc": {"projectName": "X"}}}],
        "topicdata/@group='rootGroup': no root topic, namespace groups sorted by name.")
    toc_write("toc-types", [
        tapi("T:b.Z", "type", "Z", "class", G, [], "Lib"),
        tapi("T:b.A", "type", "A", "class", G, [], "Lib"),
        tapi("T:b.NoTopic", "type", "NoTopic", "class", {"group": "list"}, [], "Lib"),
        tapi("M:b.A.Go", "member", "Go", "method", G, None, "Lib")],
        ["TOC-7", "TOC-14"], [{"name": "default", "args": {}}],
        "No root or namespaces: only types that also have topicdata group='api', sorted by id.")
    toc_write("toc-types-none", [
        tapi("T:b.A", "type", "A", "class", {"group": "list"}, [], "Lib"),
        tapi("M:b.A.Go", "member", "Go", "method", G, None, "Lib")],
        ["TOC-7"], [{"name": "default", "args": {}}],
        "Types exist but none has topicdata group='api': the TOC is empty even though members exist.")
    toc_write("toc-members", [
        tapi("M:b.Z", "member", "Z", "method", G, None, "Lib"),
        tapi("M:b.A", "member", "A", "method", G, None, "Lib"),
        tapi("X:b.Other", "other", "Other", None, G, None, "Lib")],
        ["TOC-8", "TOC-23"], [{"name": "default", "args": {"CreateVSToc": {"projectName": "Proj"}}}],
        "Only members: each one gets a leaf topic with the project name, sorted by id.")


if __name__ == "__main__":
    basic(); eii(); versions(); quirks(); af_names(); empty(); toc_fixtures()
