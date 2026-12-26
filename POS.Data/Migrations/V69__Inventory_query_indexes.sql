-- Speed up inventory catalog and lot-history lookups.
CREATE INDEX IF NOT EXISTS ix_ingredient_tracking_ingredient_purchase
    ON ingredient_tracking(ingredient_id, purchase_date DESC, id DESC);

CREATE INDEX IF NOT EXISTS ix_ingredient_tracking_ingredient_finished
    ON ingredient_tracking(ingredient_id, finished_date, purchase_date DESC, id DESC);
