# Arma app/datos/arca.tsv a partir del Excel. Uso: python3 armar_arca.py (parado en esta carpeta)
import openpyxl
D='../../app/datos/'; w=openpyxl.load_workbook(D+'Autos y camionetas Argentina 2025.xlsx',read_only=True,data_only=True)['Versiones']
SIGLAS={'BMW','GMC','RAM','MG','DS','JAC','FAW','DFSK','BAIC','KYC','ARO','GEO','GAZ','KIA'}
def ma(t): return {'CITROEN':'Citroën','SSANGYONG':'SsangYong','MCLAREN':'McLaren','CAN-AM':'Can-Am','CFMOTO':'CFMoto','MERCEDES BENZ':'Mercedes-Benz','KIA':'Kia'}.get(t) or (t if t in SIGLAS else t.title())
o=[]
for i,r in enumerate(w.iter_rows(values_only=True)):
    if i==0: assert r[9]=='Valor 2025 ($)' and r[33]=='Valor 2001 ($)'; continue
    v=[str(int(x)) if x else '' for x in r[9:34]]
    o.append('\t'.join([ma(str(r[0])),str(r[1]),str(r[2]),str(r[3]).capitalize(),str(r[5]),str(r[6]),';'.join(v).rstrip(';')]))
open(D+'arca.tsv','wb').write(('# ARCA, Bienes Personales 2025: autos y pickups. Valor fiscal en pesos por año, de 2025 para atrás (2025;2024;...;2001).\r\n# marca\tmodelo\tversion\tcarroceria\tdesde\thasta\tvalores\r\n'+'\r\n'.join(o)+'\r\n').encode('utf-8-sig'))
print(len(o))
