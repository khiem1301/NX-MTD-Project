#!/bin/bash
# usage: _body.sh file id  -> in thân test
awk -v id="Task $2()" 'index($0,id){f=1} f{print FNR": "$0} f&&/^    }$/{exit}' "$1"
