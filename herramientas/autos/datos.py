# (id, etiqueta, clave render, modelo mostrado, autor, licencia, enlace)
B='https://sketchfab.com/3d-models/none-'
CC,NC='CC BY 4.0','CC BY-NC-SA 4.0'
DIS=[
('sedan-chico-clasico','Con baúl, chico clásico (Corsa, Classic, Siena)','clio','Renault Clio sedán 2006','Ddiaz Design',NC,'019225ce59964771902ada64fdf0d89b'),
('sedan-chico','Con baúl, chico moderno (Logan, Voyage, Cronos)','logan','Renault Logan 2009','Dave Love SketchFab (Tyler_Dave)',CC,'bd250be9928342a9b6f632d80da1fdc3'),
('sedan-mediano-clasico','Con baúl, mediano clásico (Bora, Corolla viejo)','bora','Volkswagen Bora 2005','Merc_TV (szymonpasterczyk)',CC,'cd7b81c9b9434216ab27d1ea198f236e'),
('sedan-mediano','Con baúl, mediano moderno (Corolla, Cruze)','corolla','Toyota Corolla 2014','Armored Wave (armoredwave)',CC,'36f95efb0585464cae43a25a3b3392e8'),
('sedan-grande','Con baúl, grande (Passat, Mondeo)','mb','Mercedes-Benz Clase S','Black Snow (BlackSnow02)',CC,'297e1da45b874276aae24c4a8ec10982'),
('auto5-mini','5 puertas, mini (up!, Mobi, Kwid)','up','Volkswagen up!','esprit3d.website (Shogos_esprit)',CC,'65d0be2f60fe49e6bb7a016efc8e5cb3'),
('auto-chico-clasico','Chico clásico sin baúl (Gol, Palio, Clio)','gol','Volkswagen Gol 2008','Nickzin.X7 (Tr.Nicolas)',CC,'cc47a6a1c2da485bba7c061ab0d5a5c7'),
('auto5-chico','5 puertas, chico moderno (208, Onix, Gol Trend)','p208','Peugeot 208 2021','tonielpro520',CC,'c3a458884cf7434fa99b2172c96061a4'),
('auto5-mediano','5 puertas, mediano (308, Focus, Golf)','p308','Peugeot 308 2022','kevin (sohyalebret)',CC,'0d9c9c265bec42678bfc269c1a8cebc3'),
('auto3-chico','3 puertas, chico (206, Ka)','206','Peugeot 206 2000','tonielpro520',CC,'513b76a9909049f49327c0b83bc5b56b'),
('auto3-mini','3 puertas, mini con estilo (Fiat 500)','f500','Fiat 500 Abarth','attix84work',CC,'c14dac5368f94dc886dbdd78e0cd9644'),
('coupe','Coupé (Mustang)','mustang','Ford Mustang GT 2017','IsaacOldton',CC,'7dfe5e8c4198432385f596a780c043a3'),
('rural','Rural (Golf Variant, 308 SW)','variant','Volkswagen Golf Variant 2025','Ddiaz Design',NC,'78b7644c27784232b23a81a3e0c1fd51'),
('monovolumen','Monovolumen (Spin, Suran, Scenic)','scenic','Renault Grand Scenic 2018','tonielpro520',CC,'d33b4426c088419aabbc7a25f3bca8e3'),
('suv-chica','SUV chica (EcoSport, Tracker, T-Cross)','ecosport','Ford EcoSport 2020','Gov3dstudio','Standard de Sketchfab','3c1800331b5743578e4ae8b61b86b876'),
('suv-mediana','SUV mediana (Compass, Taos, Duster)','compass','Jeep Compass 2021','fazt.3ds',CC,'7181289a07794a6ead28ffd56bfbbc1d'),
('suv-grande','SUV grande (SW4)','sw4','Toyota SW4 2021','Asadawut.Kaewma',CC,'a70b997f11b7482e9affbf318a508f85'),
('todoterreno','4x4 cuadrada (Wrangler)','wrangler','Jeep Wrangler 2021','tonielpro520',CC,'49a2914dff81428998a76a3043487404'),
('pickup-chica-simple','Pickup chica, cabina simple (Saveiro, Strada)','savs','Volkswagen Saveiro 2022 cabina simple','Ddiaz Design',NC,'bd312f832dd64eb8acb01923b85283de'),
('pickup-chica-doble','Pickup chica, cabina doble (Saveiro, Strada)','savd','Volkswagen Saveiro 2025 cabina doble','Ddiaz Design',NC,'694b2c9563af4aa68c27e9025c0c87ac'),
('pickup-compacta','Pickup compacta (Montana, Toro, Oroch)','montana','Chevrolet Montana 2023','GARAGISTA (-garagista1753d1)',CC,'00a552a0fd534ea1b0d28cff3f84845d'),
('pickup-mediana-simple','Pickup mediana, cabina simple (Hilux, Ranger)','hsc','Toyota Hilux 2009 cabina simple','Shawn 684 M (adim09)',CC,'6affe0a25d104920ba33fe4f0d8157be'),
('pickup-mediana-doble','Pickup mediana, cabina doble (Hilux, Ranger, Amarok)','hdc','Toyota Hilux 2021 cabina doble','Asadawut.Kaewma',CC,'04ae6d8e07e84f55a9e1d7e3261be171'),
('pickup-grande','Pickup grande (F-150, Ram)','f150','Ford F-150 Raptor','Vehsource, VHS Mods (cyruxies)',CC,'1a7eae85629f4749b494fb1709682f0e'),
('utilitario-chico','Utilitario chico (Kangoo, Partner, Berlingo)','kangoo','Renault Kangoo 2010','Nieve5677 (niev)',CC,'d96aa1b41936459a83bb2d023bf90d84'),
('furgon','Furgón (Transit, Master, Sprinter)','transit','Ford Transit 2021','gnmsapr',CC,'7f8522ec814443108f02b1ea87e6524d'),
('suv-cuadrada','SUV chica cuadrada (Renegade)','renegade','Jeep Renegade 2021','tonielpro520',CC,'9cc773cb7f6e4f10893ea460aa11654b'),
('sedan-vento','Con baúl, mediano (Vento desde 2019)','jetta','Volkswagen Vento 2019','Ddiaz Design',NC,'c9031d4501f74639a2552539fd2dba36'),
('sedan-megane','Con baúl, mediano (Mégane II)','megane','Renault Mégane II sedán','lsshikoku (azul88007)',CC,'0b6392dcfbf74641afa77e6e7caa1f01'),
('pickup-amarok','Pickup mediana, cabina doble (Amarok)','amarok','Volkswagen Amarok 2017','Ddiaz Design',NC,'3272be01e2f946c4bda1c1b5ed73d3a4'),
('pickup-ranger','Pickup mediana, cabina doble (Ranger desde 2023)','ranger','Ford Ranger 2023','Asadawut.Kaewma',CC,'e93ac097ee9a46a4a9decca9aceed03c'),
('sedan-onix','Con baúl, chico (Onix Plus)','onix','Chevrolet Onix Plus','uzb_rx7 (uzbek_supra)',CC,'bfd798c2695847b28ab681d42abc7056'),
('suv-tracker','SUV chica (Tracker desde 2020)','tracker','Chevrolet Tracker 2026','GARAGISTA (-garagista1753d1)',CC,'fde63e1467a64c688f7072230dfa22c3'),
('sedan-cruze','Con baúl, mediano (Cruze)','cruze','Chevrolet Cruze 2017','Ddiaz Design',CC,'235872def34f43198c9c2e98ca439109'),
('auto5-etios','5 puertas, chico (Etios)','etiosh','Toyota Etios','GARAGISTA (-garagista1753d1)',CC,'b1ccdcad8db44a578bf44f7c5b2f9a1b'),
('sedan-etios','Con baúl, chico (Etios)','etioss','Toyota Etios sedán 2020','GARAGISTA (-garagista1753d1)',CC,'c83906e5609b4475bd37b178a9a269b6'),
('auto5-ka','5 puertas, chico (Ka desde 2015)','ka','Ford Ka 2016','tonielpro520',CC,'5880bbbd6a9b4038b8043b8684dacbb8'),
('auto5-argo','5 puertas, chico (Argo)','argo','Fiat Argo','wjmatos',CC,'5fd176af97884d1eabdce909f9a854ed'),
('auto5-sandero','5 puertas, chico (Sandero hasta 2014)','sandero','Dacia Sandero (Renault Sandero)','tonielpro520',CC,'313c05fa917f451eae848dd361404a85'),
('sedan-c4-lounge','Con baúl, mediano (C4 Lounge)','c4l','Citroën C4 Lounge 2018','tonielpro520',CC,'e330880f272449709c36050a393e1574'),
('auto3-fox','3 puertas, chico (Fox)','fox','Volkswagen Fox 2004','tonielpro520',CC,'2673fe0f4af14326abbdb5b8d704b4e7'),
('auto3-corsa','3 puertas, chico clásico (Corsa)','corsa','Chevrolet Corsa','zapkolenko07',CC,'e6b32a51d2874b188f28529d52226867'),
('auto5-palio','5 puertas, chico clásico (Palio)','palio','Fiat Palio ELX 2006','zapkolenko07',CC,'8cade8d6612149afb5231594b45985d9'),
('suv-duster','SUV mediana (Duster)','duster','Renault Duster','ANDREO12',CC,'a253d913f99d4611860e8dd955c476d7'),
('auto5-c3','5 puertas, chico (C3 hasta 2021)','c3','Citroën C3 2015','tonielpro520',CC,'0761dead5baf4775ac929ec0bf4c8708'),
('sedan-corolla','Con baúl, mediano (Corolla 2008 a 2013)','coro8','Toyota Corolla 2012','AlexsLaizberg','Royalty Free básica de 3DExport','https://3dexport.com/es/3d-model-toyota-corolla-e140-sedan-112909'),
]
s='sedan-chico-clasico sedan-chico sedan-mediano-clasico sedan-mediano'.split()
MAP='''Chevrolet|Classic|*|sedan|sedan-chico-clasico
Chevrolet|Corsa|*|hatchback|auto3-corsa
Chevrolet|Cruze|*|hatchback|auto5-mediano
Chevrolet|Cruze|*|sedan|sedan-cruze
Chevrolet|Montana|2023-hoy|*|pickup-compacta
Chevrolet|Montana|*|*|pickup-chica-simple
Chevrolet|Onix Plus|*|*|sedan-onix
Chevrolet|Onix|*|*|auto5-chico
Chevrolet|Prisma|*|*|sedan-chico
Chevrolet|S10|*|*|pickup-mediana-doble
Chevrolet|Spin|*|*|monovolumen
Chevrolet|Tracker|2020-hoy|*|suv-tracker
Chevrolet|Tracker|*|*|suv-chica
Citroën|Berlingo|*|*|utilitario-chico
Citroën|C3 Aircross|*|*|suv-chica
Citroën|C3|2005-2021|*|auto5-c3
Citroën|C3|*|*|auto5-chico
Citroën|C4 Cactus|*|*|suv-chica
Citroën|C4 Lounge|*|*|sedan-c4-lounge
Citroën|C4|*|*|auto5-mediano
Fiat|Argo|*|*|auto5-argo
Fiat|Cronos|*|*|sedan-chico
Fiat|Fastback|*|*|suv-chica
Fiat|Mobi|*|*|auto5-mini
Fiat|Palio|*|*|auto5-palio
Fiat|Pulse|*|*|suv-chica
Fiat|Siena|*|*|sedan-chico-clasico
Fiat|Strada|2005-2019|*|pickup-chica-simple
Fiat|Strada|*|*|pickup-chica-doble
Fiat|Toro|*|*|pickup-compacta
Fiat|Uno|2005-2010|*|auto-chico-clasico
Fiat|Uno|*|*|auto5-mini
Ford|Bronco Sport|*|*|suv-cuadrada
Ford|EcoSport|*|*|suv-chica
Ford|Fiesta|*|sedan|sedan-chico
Ford|Fiesta|2005-2010|*|auto-chico-clasico
Ford|Fiesta|*|*|auto5-chico
Ford|Focus|*|hatchback|auto5-mediano
Ford|Focus|2005-2012|*|sedan-mediano-clasico
Ford|Focus|*|*|sedan-mediano
Ford|Ka sedán|*|*|sedan-chico
Ford|Ka|2005-2014|*|auto3-chico
Ford|Ka|*|*|auto5-ka
Ford|Maverick|*|*|pickup-compacta
Ford|Ranger|2023-hoy|*|pickup-ranger
Ford|Ranger|*|*|pickup-mediana-doble
Ford|Territory|*|*|suv-mediana
Honda|Civic|*|*|sedan-mediano
Honda|Fit|*|*|auto5-chico
Honda|HR-V|*|*|suv-chica
Jeep|Commander|*|*|suv-mediana
Jeep|Compass|*|*|suv-mediana
Jeep|Renegade|*|*|suv-cuadrada
Nissan|Frontier|*|*|pickup-mediana-doble
Nissan|Kicks|*|*|suv-chica
Nissan|March|*|*|auto5-mini
Nissan|Versa|*|*|sedan-chico
Peugeot|2008|*|*|suv-chica
Peugeot|206|*|*|auto3-chico
Peugeot|207|*|sedan|sedan-chico-clasico
Peugeot|207|*|*|auto5-chico
Peugeot|208|*|*|auto5-chico
Peugeot|3008|*|*|suv-mediana
Peugeot|308|*|*|auto5-mediano
Peugeot|Partner|*|*|utilitario-chico
Renault|Alaskan|*|*|pickup-mediana-doble
Renault|Clio|*|*|auto-chico-clasico
Renault|Duster|*|*|suv-duster
Renault|Kangoo|*|*|utilitario-chico
Renault|Kwid|*|*|auto5-mini
Renault|Logan|*|*|sedan-chico
Renault|Oroch|*|*|pickup-compacta
Renault|Sandero|2005-2014|*|auto5-sandero
Renault|Sandero|*|*|auto5-chico
Renault|Stepway|2005-2014|*|auto5-sandero
Renault|Stepway|*|*|auto5-chico
Toyota|Corolla Cross|*|*|suv-mediana
Toyota|Corolla|2005-2007|*|sedan-mediano-clasico
Toyota|Corolla|2008-2013|*|sedan-corolla
Toyota|Corolla|*|*|sedan-mediano
Toyota|Etios|*|sedan|sedan-etios
Toyota|Etios|*|*|auto5-etios
Toyota|Hilux|*|*|pickup-mediana-doble
Toyota|SW4|*|*|suv-grande
Toyota|Yaris Cross|*|*|suv-chica
Toyota|Yaris|*|sedan|sedan-chico
Toyota|Yaris|*|*|auto5-chico
Volkswagen|Amarok|*|*|pickup-amarok
Volkswagen|Fox|*|*|auto3-fox
Volkswagen|Gol Trend|*|*|auto5-chico
Volkswagen|Gol|*|*|auto-chico-clasico
Volkswagen|Nivus|*|*|suv-chica
Volkswagen|Polo Classic|*|*|sedan-chico-clasico
Volkswagen|Polo|*|sedan|sedan-chico
Volkswagen|Polo|*|*|auto5-chico
Volkswagen|Saveiro|2005-2013|*|pickup-chica-simple
Volkswagen|Saveiro|*|*|pickup-chica-doble
Volkswagen|Suran|*|*|monovolumen
Volkswagen|T-Cross|*|*|suv-chica
Volkswagen|Taos|*|*|suv-mediana
Volkswagen|Vento|2019-hoy|*|sedan-vento
Volkswagen|Vento|*|*|sedan-mediano
Volkswagen|Virtus|*|*|sedan-mediano
Volkswagen|Voyage|*|*|sedan-chico'''
