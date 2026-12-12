"""Prints the UDF partition maps and file allocation of an image (P-04 check: metadata partition present?).

usage: python udf_partition_maps.py <image>
Reads the Main Volume Descriptor Sequence via the anchor at sector 256 (ECMA-167 3/10.2) and decodes the
Logical Volume Descriptor (tag 6) partition maps: type 1 = physical, type 2 = virtual/sparable/metadata
(identifier "*UDF Metadata Partition", UDF 2.50 2.2.10).
"""
import struct
import sys

SECTOR = 2048


def main(path):
    with open(path, "rb") as f:
        def sector(n):
            f.seek(n * SECTOR)
            return f.read(SECTOR)

        avdp = sector(256)
        tag = struct.unpack_from("<H", avdp, 0)[0]
        if tag != 2:
            raise SystemExit(f"no anchor at 256 (tag {tag})")
        length, location = struct.unpack_from("<II", avdp, 16)
        print(f"Anchor: main VDS at sector {location}, {length} bytes")
        for n in range(location, location + length // SECTOR):
            d = sector(n)
            tag = struct.unpack_from("<H", d, 0)[0]
            if tag == 5:  # partition descriptor
                number = struct.unpack_from("<H", d, 22)[0]
                contents = d[25:48].rstrip(b"\0").decode("ascii", "replace")
                access, start, plen = struct.unpack_from("<III", d, 184)
                print(f"Partition descriptor: number {number}, contents {contents}, access type {access}, start {start}, length {plen}")
            elif tag == 6:  # logical volume descriptor
                count = struct.unpack_from("<I", d, 268)[0]
                domain = d[217:240].rstrip(b"\0").decode("ascii", "replace")
                print(f"Logical volume: domain '{domain}', {count} partition map(s)")
                pos = 440
                for i in range(count):
                    mtype, mlen = d[pos], d[pos + 1]
                    if mtype == 1:
                        vol, part = struct.unpack_from("<HH", d, pos + 2)
                        print(f"  map {i}: type 1 (physical), partition {part}")
                    else:
                        ident = d[pos + 5:pos + 28].rstrip(b"\0").decode("ascii", "replace")
                        extra = ""
                        if ident.startswith("*UDF Metadata"):
                            part = struct.unpack_from("<H", d, pos + 38)[0]
                            meta, mirror, bitmap, unit, align, flags = struct.unpack_from("<IIIIHB", d, pos + 40)
                            extra = (f", partition {part}, metadata file at {meta}, mirror at {mirror}, "
                                     f"allocation unit {unit}, alignment {align}, duplicate flag {flags & 1}")
                        print(f"  map {i}: type 2 '{ident}'{extra}")
                    pos += mlen
            elif tag == 8:
                break


if __name__ == "__main__":
    main(sys.argv[1])
