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
]
s='sedan-chico-clasico sedan-chico sedan-mediano-clasico sedan-mediano'.split()
MAP='''Chevrolet|Classic|*|sedan|sedan-chico-clasico
Chevrolet|Corsa|*|hatchback|auto-chico-clasico
Chevrolet|Cruze|*|hatchback|auto5-mediano
Chevrolet|Cruze|*|sedan|sedan-mediano
Chevrolet|Montana|2023-hoy|*|pickup-compacta
Chevrolet|Montana|*|*|pickup-chica-simple
Chevrolet|Onix Plus|*|*|sedan-chico
Chevrolet|Onix|*|*|auto5-chico
Chevrolet|Prisma|*|*|sedan-chico
Chevrolet|S10|*|*|pickup-mediana-doble
Chevrolet|Spin|*|*|monovolumen
Chevrolet|Tracker|*|*|suv-chica
Citroën|Berlingo|*|*|utilitario-chico
Citroën|C3 Aircross|*|*|suv-chica
Citroën|C3|*|*|auto5-chico
Citroën|C4 Cactus|*|*|suv-chica
Citroën|C4 Lounge|*|*|sedan-mediano
Citroën|C4|*|*|auto5-mediano
Fiat|Argo|*|*|auto5-chico
Fiat|Cronos|*|*|sedan-chico
Fiat|Fastback|*|*|suv-chica
Fiat|Mobi|*|*|auto5-mini
Fiat|Palio|*|*|auto-chico-clasico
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
Ford|Ka|*|*|auto5-chico
Ford|Maverick|*|*|pickup-compacta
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
Renault|Duster|*|*|suv-mediana
Renault|Kangoo|*|*|utilitario-chico
Renault|Kwid|*|*|auto5-mini
Renault|Logan|*|*|sedan-chico
Renault|Oroch|*|*|pickup-compacta
Renault|Sandero|*|*|auto5-chico
Renault|Stepway|*|*|auto5-chico
Toyota|Corolla Cross|*|*|suv-mediana
Toyota|Corolla|2005-2007|*|sedan-mediano-clasico
Toyota|Corolla|*|*|sedan-mediano
Toyota|Etios|*|sedan|sedan-chico
Toyota|Etios|*|*|auto5-chico
Toyota|Hilux|*|*|pickup-mediana-doble
Toyota|SW4|*|*|suv-grande
Toyota|Yaris Cross|*|*|suv-chica
Toyota|Yaris|*|sedan|sedan-chico
Toyota|Yaris|*|*|auto5-chico
Volkswagen|Amarok|*|*|pickup-mediana-doble
Volkswagen|Fox|*|*|auto5-chico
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
