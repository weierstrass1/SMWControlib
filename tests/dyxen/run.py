"""Assemble the actual Dyxen and PIXI routines, then run the pose matrix in Mesen."""
import argparse
from pathlib import Path
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
FAMILIES = ("Normal", "Cluster", "Extended")
VARIANTS = {
    "mixed": '"s", "s", "s", "s", "s", "s", "s", "s"',
    "constant": '1, $31, $42, 2, -7, 5, "n", "n"',
    "single": '1, "s", "s", "s", "s", "s", "s", "n"',
    "empty": '0, 0, 0, 0, 0, 0, "n", "n"',
    "pair": '2, "s", 0, 0, "s", -4, "n", 3',
}


def build(asar, pixi, folder):
    asm = ROOT / "ASM"
    lines = ['lorom', 'org $008000', 'sei', 'clc', 'xce', 'rep #$30',
             'ldx #$1FFF', 'txs', 'lda #$0000', 'tcd', 'sep #$30',
             'lda #$80', 'sta $2100', 'stz $4200', 'stz $2101', 'stz $2133',
             'stz $212D', 'stz $212E', 'stz $212F', 'stz $2131',
             'lda #$10', 'sta $212C', 'lda #$0F', 'sta $2100',
             'stz $63', 'jmp $8100', 'org $008100', 'nop',
             'WaitFrame:', 'lda $63', 'bne WaitFrame', 'ldx #$03', 'lda $60', 'asl', 'tay',
             'lda #$A5', 'jsr Dispatch', 'jmp $8120', 'org $008120',
             'stx $61', 'php', 'pla', 'sta $62', 'rep #$20', 'tsc',
             'sta $68', 'sep #$20', 'nop', 'jmp $8100',
             'Dispatch:', 'tyx', 'jmp (Vectors,x)', 'Vectors:']
    for family in FAMILIES:
        for variant in VARIANTS:
            lines.append(f'dw Call{family}{variant}')
    lines += ['!addr = 0', '!PoseIndex = $1504', '!FlipState = $1510',
              '!DyxenOamLastFrame = $7E1F50', '!DyxenOamCursor = $7E1F51',
              '!DyxenOamSlots = "$10,$38,$90,$FC"']
    for name, address in zip(
        'cluster_x_low cluster_x_high cluster_y_low cluster_y_high extended_x_low extended_x_high extended_y_low extended_y_high'.split(),
        (0x1e16, 0x1e3e, 0x1e02, 0x1e2a, 0x171f, 0x1733, 0x1715, 0x1729)):
        lines.append(f'!{name} = ${address:04X}')
    for addr in '186C 14E0 E4 15A0 15C4 14D4 190F D8 15EA'.split():
        lines.append(f'!{addr} = ${addr}')
    for name in ('DyxenOamConfig', 'DyxenGraphics'):
        lines.append(f'incsrc "{(asm / "ExtraDefines" / (name + ".asm")).as_posix()}"')
    for name in ('GetDrawInfo', 'FinishOAMWrite', 'DyxenFindOam200', 'DyxenValidateTile200'):
        src = (asm / 'Routines' if name.startswith('Dyxen') else pixi) / (name + '.asm')
        lines.extend([f'macro {name}()', f'jsl Impl{name}', 'endmacro',
                      f'macro Body{name}()', f'incsrc "{src.as_posix()}"', 'endmacro',
                      f'Impl{name}:', f'%Body{name}()'])
    for family in FAMILIES:
        for variant, args in VARIANTS.items():
            lines += [f'Call{family}{variant}:', 'ldx #$03', 'phb', 'phk', 'plb',
                      f'jsr Draw{family}{variant}', 'plb', 'rts',
                      f'Draw{family}{variant}:', f'%DyxenDraw{family}({args})', 'rts']
    lines += ['PoseStarts: dw 0,1,260', 'PoseTileCounts: db 1,0,3']
    # Distinct shapes before and after the 8-bit table-index boundary.
    for name, values in {
        'Tiles': [0x21, 0x31, 0x45, 0x62, 0x13, 0x57],
        'Properties': [0x03, 0x42, 0x86, 0x04, 0x43, 0x87],
        'Sizes': [0, 2, 0, 2, 0, 2],
        'XOffset': [2, -7, 10, -12, 5, 72],
        'YOffset': [-5, 5, 9, -8, 7, -3],
        'XOffsetFlip': [-10, -9, -18, -4, -13, -88],
        'YOffsetFlip': [-3, -21, -17, -8, -15, -13],
    }.items():
        lines += [name + ':', 'db ' + ','.join(str(v & 255) for v in values[:3]),
                  'fillbyte $DA', 'fill 257', 'db ' + ','.join(str(v & 255) for v in values[3:])]
    lines += ['assert pc() <= $00FFC0', 'org $00FFC0', 'db "DYXEN POSE TEST      "',
              'db $20,$00,$05,$00,$01,$00,$00', 'dw $FFFF,$0000',
              'org $00FFFC', 'dw $8000,$8000']
    source, rom = folder / 'test.asm', folder / 'test.sfc'
    source.write_text('\n'.join(lines), encoding='utf8')
    rom.write_bytes(bytes(32768))
    subprocess.run([asar, '--no-title-check', source, rom], check=True)
    return rom


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ('asar', 'mesen', 'pixi-routines'):
        parser.add_argument('--' + option, type=Path, required=True)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as temp:
        rom = build(args.asar.resolve(), args.pixi_routines.resolve(), Path(temp))
        result = subprocess.run([args.mesen.resolve(), '--testRunner', '--enableStdout',
                                 HERE / 'poses.lua', rom], timeout=120,
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        log = result.stdout.decode('utf8', errors='replace')
        print('\n'.join(line for line in log.splitlines()
                        if line and not line.startswith('[CPU] Uninitialized memory read')))
        print(f'Mesen exit code: {result.returncode}')
        if 'TOTAL ' not in log:
            raise SystemExit('Mesen did not finish the test matrix.')
        raise SystemExit(result.returncode)
