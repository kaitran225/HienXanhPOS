-- Normalise menu image file names and fill the iced variants from shared photos.
UPDATE menu_items SET image_path = '/images/menu/ca-phe-den-da.jpg' WHERE name = 'Cà phê đen đá';
UPDATE menu_items SET image_path = '/images/menu/ca-phe-sua-da.jpg' WHERE name = 'Cà phê sữa đá';
UPDATE menu_items SET image_path = '/images/menu/ca-phe-kem-muoi.jpg' WHERE name = 'Cà phê kem muối';
