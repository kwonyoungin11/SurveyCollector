#!/bin/bash
set -euo pipefail
G='\033[0;32m';R='\033[0;31m';Y='\033[1;33m';N='\033[0m'
CMD="${1:-help}";PH="${2:-}";shift 2 2>/dev/null||true;MSG="${*:-}"
CP=".claude/CHECKPOINT.md";VIS="docs/PROJECT-VISION.md"
case "$CMD" in
check)
  [ ! -f "$CP" ]&&{ [ "$PH" = "00" ]&&echo -e "${G}✅ Phase 00 시작${N}"&&exit 0;echo -e "${R}❌ CHECKPOINT.md 없음. Phase 00부터 시작하세요.${N}";exit 1;}
  PR=$((10#$PH-1));PR=$(printf "%02d" $PR)
  grep -q "PHASE-${PR}-DONE" "$CP" 2>/dev/null&&echo -e "${G}✅ Phase $PR 완료 확인 — Phase $PH 진행 가능${N}"||{ echo -e "${R}❌ Phase $PR 미완료${N}";exit 1;}
  [ -f "$VIS" ]&&echo -e "${Y}📋 PROJECT-VISION.md를 읽고 원래 목표와 대조하세요${N}"
  ;;
complete)
  mkdir -p .claude docs;TS=$(date '+%Y-%m-%d %H:%M')
  [ ! -f "$CP" ]&&printf "# 프로젝트 체크포인트\n\n" >"$CP"
  printf "## Phase %s 완료 ✅ (%s)\n- %s\n<!-- PHASE-%s-DONE -->\n\n" "$PH" "$TS" "$MSG" "$PH">>"$CP"
  echo -e "${G}✅ Phase $PH 완료 기록 ($TS)${N}";;
status)[ -f "$CP" ]&&grep "^## Phase" "$CP"||echo "진행 기록 없음";;
vision)[ -f "$VIS" ]&&cat "$VIS"||echo "PROJECT-VISION.md 없음";;
*)echo "사용법: phase-gate.sh {check|complete|status|vision} [번호] [메모]";;
esac
