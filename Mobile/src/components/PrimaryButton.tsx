import React from 'react';
import { Text, Pressable, ActivityIndicator, View } from 'react-native';
import { colors } from '../theme/colors';

interface PrimaryButtonProps {
  title: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary' | 'outline' | 'danger';
  isLoading?: boolean;
  disabled?: boolean;
  icon?: React.ReactNode;
  className?: string;
  size?: 'sm' | 'md' | 'lg';
}

export const PrimaryButton: React.FC<PrimaryButtonProps> = ({
  title,
  onPress,
  variant = 'primary',
  isLoading = false,
  disabled = false,
  icon,
  className = '',
  size = 'lg',
}) => {
  const unavailable = disabled || isLoading;
  const foreground = variant === 'primary' ? colors.white
    : variant === 'secondary' ? colors.primary.DEFAULT
    : variant === 'danger' ? colors.status.error : colors.text.primary;
  const buttonIcon = React.isValidElement<{ color?: string }>(icon) && icon.type !== React.Fragment
    ? React.cloneElement(icon, { color: foreground }) : icon;
  const getButtonStyles = () => {
    switch (variant) {
      case 'secondary':
        return 'bg-primary-subtle border border-primary/20';
      case 'outline':
        return 'bg-white border border-border';
      case 'danger':
        return 'bg-red-50 border border-red-200';
      case 'primary':
      default:
        return 'bg-primary';
    }
  };

  const getTextStyles = () => {
    switch (variant) {
      case 'secondary':
        return 'text-primary font-semibold';
      case 'outline':
        return 'text-navy font-semibold';
      case 'danger':
        return 'text-danger font-semibold';
      case 'primary':
      default:
        return 'text-white font-bold';
    }
  };

  const getSizeStyles = () => {
    switch (size) {
      case 'sm':
        return 'min-h-10 px-4 py-1 rounded-xl';
      case 'md':
        return 'min-h-12 px-5 py-2 rounded-2xl';
      case 'lg':
      default:
        return 'min-h-14 px-6 py-3 rounded-2xl';
    }
  };

  return (
    <Pressable
      onPress={onPress}
      disabled={unavailable}
      accessibilityRole="button"
      accessibilityLabel={title}
      accessibilityState={{ disabled: unavailable, busy: isLoading }}
      style={({ pressed }) => ({ opacity: unavailable ? 0.5 : pressed ? 0.85 : 1 })}
      className={`flex-row items-center justify-center shadow-sm ${getButtonStyles()} ${getSizeStyles()} ${className}`}
    >
      {isLoading ? (
        <ActivityIndicator color={foreground} />
      ) : (
        <View className="flex-row items-center justify-center max-w-full">
          {buttonIcon ? <View className="mr-2 shrink-0">{buttonIcon}</View> : null}
          <Text className={`text-base text-center shrink ${getTextStyles()}`}>{title}</Text>
        </View>
      )}
    </Pressable>
  );
};

export default PrimaryButton;
