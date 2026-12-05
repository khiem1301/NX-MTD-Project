import { Suspense } from 'react';
import { Col, Row, Skeleton, Typography } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { MealSettingsSlot, OrderLimitsSlot, SkillFactorsSlot } from './featureSlots';

const SECTIONS = [
  { key: 'order-limits', Section: OrderLimitsSlot },
  { key: 'meal-settings', Section: MealSettingsSlot },
  { key: 'skill-factors', Section: SkillFactorsSlot },
];

/** DEV-ALL-230: gộp trần nhập liệu, giờ chốt suất ăn và hệ số TGQĐ vào một màn của Admin. */
export function SystemSettingsPage() {
  return (
    <>
      <Typography.Title level={4}>{MESSAGES.systemSettings.title}</Typography.Title>
      <Row gutter={[16, 16]} align="top">
        {SECTIONS.map(({ key, Section }) => (
          <Col key={key} xs={24} lg={12} xxl={8}>
            <Suspense fallback={<Skeleton active />}>
              <Section />
            </Suspense>
          </Col>
        ))}
      </Row>
    </>
  );
}
