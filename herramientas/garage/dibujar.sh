cd /tmp/d; R=/tmp/d/r3
[ -s $R/fin.exr ] || python3 garage.py x $R/fin.exr 1.5 80 g0,g1,g2,g3,g4,w,h,cam,dof 2>&1 | grep "LISTO\|rror"
for g in nada w g0 g1 g2 g3 g4; do [ -s $R/$g.exr ] || python3 garage.py x $R/$g.exr 0.75 32 $g 2>&1 | grep "LISTO\|rror"; done
[ -s $R/todo.exr ] || python3 garage.py x $R/todo.exr 1.5 64 g0,g1,g2,g3,g4,w 2>&1 | grep "LISTO\|rror"; echo FIN
