"""Helpers to emit MRefBuilder-shaped reflection XML for synthetic fixtures."""
from xml.sax.saxutils import quoteattr, escape


def attrs(d):
    return "".join(f" {k}={quoteattr(str(v))}" for k, v in d.items() if v is not None)


def el(tag, a=None, *children, text=None):
    a = a or {}
    inner = "".join(c for c in children if c)
    if text is not None:
        inner = escape(text) + inner
    if not inner:
        return f"<{tag}{attrs(a)} />"
    return f"<{tag}{attrs(a)}>{inner}</{tag}>"


def tref(api, **kw):
    return el("type", {"api": api, "ref": "true", **kw})


def attribute(type_api, value=None):
    arg = el("argument", {}, tref("T:System.String"), el("value", {}, text=value)) if value is not None else ""
    return el("attribute", {}, tref(type_api), arg)


def assembly(name, version, file_version=None, info_version=None, aptca=False, extra_attrs=()):
    attrs_ = []
    if file_version is not None:
        attrs_.append(attribute("T:System.Reflection.AssemblyFileVersionAttribute", file_version))
    if info_version is not None:
        attrs_.append(attribute("T:System.Reflection.AssemblyInformationalVersionAttribute", info_version))
    if aptca:
        attrs_.append(attribute("T:System.Security.AllowPartiallyTrustedCallersAttribute"))
    attrs_.extend(extra_attrs)
    return el("assembly", {"name": name},
              el("assemblydata", {"version": version, "culture": "", "key": "0024", "hash": "SHA1"}),
              el("attributes", {}, *attrs_) if attrs_ else "")


def library(asm, version="1.0.0.0"):
    return el("library", {"assembly": asm, "module": asm, "kind": "DynamicallyLinkedLibrary"},
              el("assemblydata", {"version": version}))


def containers(asm, ns, type_api=None, extra=""):
    return el("containers", {}, library(asm), el("namespace", {"api": ns}),
              tref(type_api) if type_api else "", extra)


def param(name, type_api=None, inner=None):
    if inner is not None:
        return el("parameter", {"name": name}, inner)
    return el("parameter", {"name": name}, tref(type_api))


def namespace(nid, name, elements, extra=""):
    return el("api", {"id": nid}, el("apidata", {"name": name, "group": "namespace"}),
              el("elements", {}, *[e if e.startswith("<") else el("element", {"api": e}) for e in elements]), extra)


def type_api(tid, name, subgroup, asm, ns, elements=(), ancestors=("T:System.Object",), descendents=(),
             extra="", templates=None, containing=None):
    family = el("family", {},
                el("ancestors", {}, *[tref(a) for a in ancestors]) if ancestors else "",
                el("descendents", {}, *[tref(d) for d in descendents]) if descendents else "")
    return el("api", {"id": tid},
              el("apidata", {"name": name, "group": "type", "subgroup": subgroup}),
              el("typedata", {"visibility": "public", "serializable": "false"}),
              templates or "",
              family if (ancestors or descendents) else "",
              el("elements", {}, *[e if e.startswith("<") else el("element", {"api": e}) for e in elements]),
              containers(asm, ns, containing),
              extra)


def member(mid, name, subgroup, asm, ns, type_id, subsub=None, params=(), returns=None, eii=None,
           visibility="public", virtual=None, templates=None, extra="", proc=True, versions=None,
           memberdata_extra=None, proc_extra=None):
    md = {"visibility": visibility, **(memberdata_extra or {})}
    pd = None
    if proc and subgroup in ("method", "constructor", "property", "event"):
        pd = {"virtual": virtual} if virtual else {}
        if eii:
            pd["eii"] = "true"
        pd.update(proc_extra or {})
    implements = ""
    if eii:
        implements = el("implements", {}, el("member", {"api": eii[1]}, tref(eii[0])))
    return el("api", {"id": mid},
              el("apidata", {"name": name, "group": "member", "subgroup": subgroup, "subsubgroup": subsub}),
              el("memberdata", md),
              el("proceduredata", pd) if pd is not None else "",
              templates or "",
              el("parameters", {}, *params) if params else "",
              el("returns", {}, returns) if returns else "",
              implements,
              containers(asm, ns, type_id),
              extra,
              versions or "")


def inline_ext(api, name, params, extra_attrs=None, subsub="extension"):
    return el("element", {"api": api, "source": "extension", **(extra_attrs or {})},
              el("apidata", {"name": name, "group": "member", "subgroup": "method", "subsubgroup": subsub}),
              el("parameters", {}, *params),
              el("memberdata", {"visibility": "public", "static": "true"}))


def reflection(assemblies, apis, root_attrs=None, extra_root="", apis_attrs=None):
    return ('<?xml version="1.0" encoding="utf-8"?>\n' +
            el("reflection", root_attrs or {}, el("assemblies", {}, *assemblies),
               el("apis", apis_attrs or {}, *apis), extra_root))


def pretty(xml):
    import xml.dom.minidom
    return xml_dom_pretty(xml)


def xml_dom_pretty(s):
    import xml.dom.minidom as m
    d = m.parseString(s.encode("utf-8"))
    out = d.toprettyxml(indent="  ", encoding="utf-8").decode("utf-8")
    return "\n".join(l for l in out.splitlines() if l.strip()) + "\n"
