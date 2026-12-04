"""Build private-clock shaders from installed game assets (UnityPy 1.25.4).

Usage: python Build-WorldShaders.py <game StreamingAssets directory>
GPU instructions, properties and render states remain unchanged. Unity stores
constant-buffer bindings in both parsed metadata and compressed programs; both
copies need equal-length renames to preserve offsets and DXBC instructions.
"""
import sys
from pathlib import Path

import UnityPy
from UnityPy.helpers.CompressionHelper import compress_lz4, decompress_lz4

NAMES = ("ScrollingTendrils2", "CloudTendrils", "Laserbeam", "PixelExplosion")
RENAMES = {"UnityPerCamera": "JotabroClockCB", "_Time": "_JNow"}


def build(source, output):
    output.mkdir(parents=True, exist_ok=True)
    pending = set(NAMES)
    for path in sorted(source.glob("*.assetbundle")):
        if path.name == "sharedsounds.assetbundle":
            continue
        env = UnityPy.load(str(path))
        for shader in env.objects:
            if shader.type.name != "Shader":
                continue
            tree = shader.read_typetree()
            name = tree["m_ParsedForm"]["m_Name"].rsplit("/", 1)[-1]
            if name not in pending:
                continue
            tree["m_ParsedForm"]["m_Name"] = "Jotabro/" + name
            for sub in tree["m_ParsedForm"]["m_SubShaders"]:
                for shader_pass in sub["m_Passes"]:
                    indices = dict(shader_pass["m_NameIndices"])
                    inverse = {v: k for k, v in indices.items()}
                    for stage in ("progVertex", "progFragment", "progGeometry", "progHull", "progDomain"):
                        for program in shader_pass[stage]["m_SubPrograms"]:
                            for buffer in program["m_ConstantBuffers"]:
                                if inverse[buffer["m_NameIndex"]] == "UnityPerCamera":
                                    params = buffer["m_VectorParams"] + buffer["m_MatrixParams"]
                                    assert all(inverse[p["m_NameIndex"]] == "_Time" for p in params), name
                    shader_pass["m_NameIndices"] = [(RENAMES.get(k, k), v) for k, v in indices.items()]
            packed_programs = bytearray()
            offsets, lengths = [], []
            blob = bytes(tree["compressedBlob"])
            for offset, length, size in zip(tree["offsets"], tree["compressedLengths"], tree["decompressedLengths"]):
                raw = decompress_lz4(blob[offset:offset + length], size)
                for old, new in RENAMES.items():
                    assert len(old) == len(new)
                    raw = raw.replace(old.encode(), new.encode())
                packed = compress_lz4(raw)
                offsets.append(len(packed_programs))
                lengths.append(len(packed))
                packed_programs.extend(packed)
            tree["offsets"], tree["compressedLengths"] = offsets, lengths
            tree["compressedBlob"] = list(packed_programs)
            shader.save_typetree(tree)
            assets = shader.assets_file
            manifest = next(o for o in assets.objects.values() if o.type.name == "AssetBundle")
            info = manifest.read_typetree()
            bundle_name = "jotabro-clock-" + name.lower()
            pointer = {"m_FileID": 0, "m_PathID": shader.path_id}
            info["m_Name"] = info["m_AssetBundleName"] = bundle_name
            info["m_PreloadTable"] = [pointer]
            info["m_Container"] = [(name + ".shader", {"preloadIndex": 0, "preloadSize": 1, "asset": pointer})]
            info["m_Dependencies"] = []
            manifest.save_typetree(info)
            assets.objects = {manifest.path_id: manifest, shader.path_id: shader}
            assets.externals = []
            assets.name = "CAB-" + bundle_name
            bundle = assets.parent
            bundle.files = {assets.name: assets}
            target = output / (name + ".assetbundle")
            target.write_bytes(bundle.save(packer="lz4"))
            print(target, target.stat().st_size)
            pending.remove(name)
        if not pending:
            break
    if pending:
        raise RuntimeError("Shaders not found: " + str(pending))


if __name__ == "__main__":
    build(Path(sys.argv[1]), Path(__file__).resolve().parents[1] / "_Mod" / "shaders")
